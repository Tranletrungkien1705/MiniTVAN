using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniTVAN.Endpoints;
using Xunit;

namespace MiniTVAN.Tests;

public sealed class WebhookDlqTests
{
    private static async Task<(WebApplication app, HttpClient client, string dbPath)> StartAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minitvan_wh_{Guid.NewGuid():N}.db");
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}"
        });

        var app = builder.Build();
        app.MapWebhookDlqEndpoints();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, new HttpClient { BaseAddress = new Uri(addr) }, dbPath);
    }

    private static async Task CleanupAsync(WebApplication app, HttpClient client, string dbPath)
    {
        client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    [Fact]
    public async Task WebhookDlq_SeedsDomainEvents_VerifiesHmac_AndReplaysSingleAndBatch()
    {
        var (app, client, dbPath) = await StartAsync();
        try
        {
            // 1. List & seed check (>= 10 realistic MiniTVAN events)
            var listResp = await client.GetAsync("/api/v1/webhook-dlq");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
            var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
            var items = listJson.GetProperty("items");
            Assert.True(items.GetArrayLength() >= 10);
            Assert.Equal("MiniTVAN", listJson.GetProperty("appCode").GetString());

            var eventTypes = listJson.GetProperty("eventTypes").EnumerateArray().Select(x => x.GetString()).ToHashSet();
            Assert.Contains("tct.message.200.sent", eventTypes);
            Assert.Contains("tct.message.202.code_issued", eventTypes);
            Assert.Contains("tct.message.204.error", eventTypes);
            Assert.Contains("tct.message.300.04ss_sent", eventTypes);
            Assert.Contains("erp.invoice.callback", eventTypes);

            var secret = listJson.GetProperty("defaultSecret").GetString()!;

            // 2. Filter check (status=DLQ_Failed)
            var dlqResp = await client.GetAsync("/api/v1/webhook-dlq?status=DLQ_Failed");
            Assert.Equal(HttpStatusCode.OK, dlqResp.StatusCode);
            var dlqJson = await dlqResp.Content.ReadFromJsonAsync<JsonElement>();
            var dlqItems = dlqJson.GetProperty("items").EnumerateArray().ToList();
            Assert.True(dlqItems.Count >= 3);
            Assert.All(dlqItems, it => Assert.Equal("DLQ_Failed", it.GetProperty("status").GetString()));

            // 3. HMAC-SHA256 verification (valid & tampered)
            var first = dlqItems[0];
            var firstId = first.GetProperty("id").GetString()!;
            var payload = first.GetProperty("requestPayloadJson").GetString()!;
            var sig = first.GetProperty("signatureHeader").GetString()!;
            Assert.StartsWith("sha256=", sig);

            var verifyOk = await client.PostAsJsonAsync("/api/v1/webhook-dlq/verify-hmac", new { payload, secret, signature = sig });
            Assert.Equal(HttpStatusCode.OK, verifyOk.StatusCode);
            var okBody = await verifyOk.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(okBody.GetProperty("valid").GetBoolean());

            var verifyBad = await client.PostAsJsonAsync("/api/v1/webhook-dlq/verify-hmac", new { payload = payload + " ", secret, signature = sig });
            Assert.Equal(HttpStatusCode.OK, verifyBad.StatusCode);
            var badBody = await verifyBad.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(badBody.GetProperty("valid").GetBoolean());

            // 4. Single replay transitions DLQ_Failed -> Delivered & increments retryCount
            var oldRetry = first.GetProperty("retryCount").GetInt32();
            var replayResp = await client.PostAsJsonAsync($"/api/v1/webhook-dlq/{firstId}/replay", new { note = "Unit test replay" });
            Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
            var replayBody = await replayResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(replayBody.GetProperty("ok").GetBoolean());
            var updatedItem = replayBody.GetProperty("item");
            Assert.Equal("Delivered", updatedItem.GetProperty("status").GetString());
            Assert.Equal(200, updatedItem.GetProperty("httpStatusCode").GetInt32());
            Assert.Equal(oldRetry + 1, updatedItem.GetProperty("retryCount").GetInt32());
            Assert.Equal("DLQ_Failed", replayBody.GetProperty("diff").GetProperty("before").GetProperty("status").GetString());
            Assert.Equal("Delivered", replayBody.GetProperty("diff").GetProperty("after").GetProperty("status").GetString());

            // 5. Batch replay remaining DLQ items atomically
            var batchIds = dlqItems.Skip(1).Take(2).Select(x => x.GetProperty("id").GetString()!).ToList();
            var batchResp = await client.PostAsJsonAsync("/api/v1/webhook-dlq/batch-replay", new { ids = batchIds, note = "Batch replay test" });
            Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
            var batchBody = await batchResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(batchIds.Count, batchBody.GetProperty("replayedCount").GetInt32());
            Assert.All(batchBody.GetProperty("items").EnumerateArray(), x => Assert.Equal("Delivered", x.GetProperty("status").GetString()));
        }
        finally
        {
            await CleanupAsync(app, client, dbPath);
        }
    }

    [Fact]
    public async Task WebhooksV1_DeliveriesDetailEndpointPing_AndDlqBatchReplay_WorkEndToEnd()
    {
        var (app, client, dbPath) = await StartAsync();
        try
        {
            // 1. /api/v1/webhooks/deliveries returns items, endpoints, deadLetters, summary
            var listResp = await client.GetAsync("/api/v1/webhooks/deliveries");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
            var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(listJson.GetProperty("items").GetArrayLength() >= 12);
            Assert.True(listJson.GetProperty("endpoints").GetArrayLength() >= 4);
            Assert.True(listJson.GetProperty("deadLetters").GetArrayLength() >= 4);

            // 2. /api/v1/webhooks/deliveries/{id} returns attempts & hmac verification
            var firstDlq = listJson.GetProperty("items").EnumerateArray()
                .First(x => x.GetProperty("status").GetString() == "DLQ_Failed");
            var firstId = firstDlq.GetProperty("id").GetString()!;

            var detailResp = await client.GetAsync($"/api/v1/webhooks/deliveries/{firstId}");
            Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
            var detailJson = await detailResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(detailJson.GetProperty("attempts").GetArrayLength() >= 1);
            Assert.True(detailJson.GetProperty("hmac").GetProperty("valid").GetBoolean());

            // 3. /api/v1/webhooks/deliveries/{id}/replay transitions to Delivered & logs new attempt
            var replayResp = await client.PostAsJsonAsync($"/api/v1/webhooks/deliveries/{firstId}/replay", new { note = "V1 replay" });
            Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
            var replayJson = await replayResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Delivered", replayJson.GetProperty("item").GetProperty("status").GetString());
            Assert.Equal("REPLAYED", replayJson.GetProperty("deadLetter").GetProperty("status").GetString());

            // 4. /api/v1/webhooks/endpoints/{id}/test-ping checks HMAC & updates endpoint latency
            var epId = listJson.GetProperty("endpoints")[0].GetProperty("id").GetString()!;
            var pingResp = await client.PostAsJsonAsync($"/api/v1/webhooks/endpoints/{epId}/test-ping", new { executeLiveHttp = false });
            Assert.Equal(HttpStatusCode.OK, pingResp.StatusCode);
            var pingJson = await pingResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(pingJson.GetProperty("ok").GetBoolean());
            Assert.Equal(200, pingJson.GetProperty("ping").GetProperty("statusCode").GetInt32());
            Assert.StartsWith("sha256=", pingJson.GetProperty("ping").GetProperty("signatureHeader").GetString());

            // 5. /api/v1/webhooks/dlq/replay-batch with replayAllDlq=true drains remaining DLQ items
            var batchResp = await client.PostAsJsonAsync("/api/v1/webhooks/dlq/replay-batch", new { replayAllDlq = true, note = "Drain all DLQ" });
            Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
            var batchJson = await batchResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(batchJson.GetProperty("replayedCount").GetInt32() >= 3);
        }
        finally
        {
            await CleanupAsync(app, client, dbPath);
        }
    }
}
