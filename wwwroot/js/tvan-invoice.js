// TVAN Invoice 1:1 calculation engine (port từ invoice.js & invoice_CKTM.js)
// - isCktm === true (FlagCKTM="1"): dòng DISCOUNT cộng DƯƠNG vào TotalValInvoice, TotalValDiscount, TotalValVAT & các bucket thuế suất
// - isCktm === false (FlagCKTM="0"): dòng DISCOUNT TRỪ vào TotalValInvoice, TotalValVAT & các bucket thuế suất
// - HDBH (InvoiceType == "02GTTT" || "2"): TotalValVAT = 0; nếu FlagGiamTru20 checked -> TotalGiamTru20 = Amount * 0.01 * 0.20, TotalValPmt = Amount - TotalGiamTru20 + TotalValFees

(function (win) {
    'use strict';

    function round2(v) {
        return Math.round((Number(v) || 0) * 100) / 100;
    }

    function readNum(el) {
        if (!el) return 0;
        var n = parseFloat(el.value);
        return isNaN(n) ? 0 : n;
    }

    function setVal(id, val) {
        var el = document.getElementById(id);
        if (el) el.value = val;
    }

    function docSoVietNam(amount, currencyCode) {
        var n = Math.round(Math.abs(Number(amount) || 0));
        if (n === 0) return 'Không ' + (currencyCode === 'USD' ? 'đô la Mỹ' : 'đồng');
        var units = ['', 'một', 'hai', 'ba', 'bốn', 'năm', 'sáu', 'bảy', 'tám', 'chín'];
        var scales = ['', ' nghìn', ' triệu', ' tỷ', ' nghìn tỷ'];
        function readThree(num, full) {
            var h = Math.floor(num / 100);
            var t = Math.floor((num % 100) / 10);
            var u = num % 10;
            var s = '';
            if (h > 0 || full) s += units[h] + ' trăm';
            if (t > 1) {
                s += (s ? ' ' : '') + units[t] + ' mươi';
                if (u === 1) s += ' mốt';
                else if (u === 5) s += ' lăm';
                else if (u > 0) s += ' ' + units[u];
            } else if (t === 1) {
                s += (s ? ' ' : '') + 'mười';
                if (u === 5) s += ' lăm';
                else if (u > 0) s += ' ' + units[u];
            } else if (u > 0) {
                if (s) s += ' linh ' + units[u];
                else s += units[u];
            }
            return s.trim();
        }
        var parts = [];
        var i = 0;
        while (n > 0 && i < scales.length) {
            var chunk = n % 1000;
            if (chunk > 0) {
                var full = Math.floor(n / 1000) > 0;
                parts.unshift(readThree(chunk, full) + scales[i]);
            }
            n = Math.floor(n / 1000);
            i++;
        }
        var text = parts.join(' ').trim();
        if (amount < 0) text = 'âm ' + text;
        text = text.charAt(0).toUpperCase() + text.slice(1);
        var suffix = currencyCode === 'USD' ? ' đô la Mỹ' : (currencyCode === 'EUR' ? ' euro' : ' đồng');
        return text + suffix;
    }

    function buildDetailRowHtml(idx, row, defaultType) {
        var r = row || {};
        var type = (r.invoiceDtlType || defaultType || 'GOODS').toUpperCase();
        var vatCode = (r.vatRateCode || 'VAT10').toUpperCase();
        var vatRate = (r.vatRate !== undefined && r.vatRate !== null) ? r.vatRate : 10;
        var types = ['GOODS', 'DISCOUNT', 'FEES', 'PHI', 'PROMOTION', 'NOTES'];
        var typeOpts = types.map(function (t) {
            return '<option value="' + t + '"' + (t === type ? ' selected' : '') + '>' + t + '</option>';
        }).join('');
        var vats = [
            ['VAT10', '10', '10%'],
            ['VAT8', '8', '8%'],
            ['VAT5', '5', '5%'],
            ['VAT0', '0', '0%'],
            ['VATNULL', '0', 'KCT'],
            ['KKKNT', '0', 'KKKNT']
        ];
        var vatOpts = vats.map(function (v) {
            return '<option value="' + v[0] + '" data-rate="' + v[1] + '"' + (v[0] === vatCode ? ' selected' : '') + '>' + v[2] + '</option>';
        }).join('');

        function esc(s) {
            return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');
        }

        return '' +
            '<td><select name="details[' + idx + '].InvoiceDtlType" class="form-select form-select-sm dtl-type" onchange="tvanInvoice.recalc()">' + typeOpts + '</select></td>' +
            '<td><input name="details[' + idx + '].SpecCode" class="form-control form-control-sm" value="' + esc(r.specCode || (defaultType === 'DISCOUNT' ? 'CKTM0' : 'SP0') + (idx + 1)) + '" /></td>' +
            '<td><input name="details[' + idx + '].SpecName" class="form-control form-control-sm" value="' + esc(r.specName || '') + '" placeholder="Tên hàng hóa / chiết khấu..." />' +
            '<input type="hidden" name="details[' + idx + '].ProductId" value="' + esc(r.productId || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].ProductName" value="' + esc(r.productName || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InventoryCode" value="' + esc(r.inventoryCode || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].UnitCode" value="' + esc(r.unitCode || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InvoiceDcf1" value="' + esc(r.invoiceDcf1 || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InvoiceDcf2" value="' + esc(r.invoiceDcf2 || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InvoiceDcf3" value="' + esc(r.invoiceDcf3 || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InvoiceDcf4" value="' + esc(r.invoiceDcf4 || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].InvoiceDcf5" value="' + esc(r.invoiceDcf5 || '') + '" />' +
            '<input type="hidden" name="details[' + idx + '].Remark" value="' + esc(r.remark || '') + '" /></td>' +
            '<td><input name="details[' + idx + '].UnitName" class="form-control form-control-sm" value="' + esc(r.unitName || (defaultType === 'DISCOUNT' ? 'Lần' : 'Cái')) + '" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].Qty" class="form-control form-control-sm text-end dtl-qty" value="' + (r.qty !== undefined ? r.qty : 1) + '" oninput="tvanInvoice.onLineInput(this)" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].UnitPrice" class="form-control form-control-sm text-end dtl-price" value="' + (r.unitPrice !== undefined ? r.unitPrice : 0) + '" oninput="tvanInvoice.onLineInput(this)" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].DiscountRate" class="form-control form-control-sm text-end dtl-discrate" value="' + (r.discountRate !== undefined ? r.discountRate : 0) + '" oninput="tvanInvoice.onLineInput(this)" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].ValDiscount" class="form-control form-control-sm text-end dtl-valdisc" value="' + (r.valDiscount !== undefined ? r.valDiscount : 0) + '" oninput="tvanInvoice.onManualVal(this)" /></td>' +
            '<td><select name="details[' + idx + '].VatRateCode" class="form-select form-select-sm dtl-vatcode" onchange="tvanInvoice.syncVat(this)">' + vatOpts + '</select>' +
            '<input type="hidden" name="details[' + idx + '].VatRate" class="dtl-vatrate" value="' + vatRate + '" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].ValInvoice" class="form-control form-control-sm text-end dtl-val" value="' + (r.valInvoice !== undefined ? r.valInvoice : 0) + '" oninput="tvanInvoice.onManualVal(this)" /></td>' +
            '<td><input type="number" step="0.01" name="details[' + idx + '].ValTax" class="form-control form-control-sm text-end dtl-tax" value="' + (r.valTax !== undefined ? r.valTax : 0) + '" readonly /></td>' +
            '<td class="text-center"><button type="button" class="btn btn-sm btn-outline-danger py-0 px-1" onclick="tvanInvoice.removeRow(this)">&times;</button></td>';
    }

    var state = { isCktm: false };

    function init(opts) {
        state.isCktm = !!(opts && opts.isCktm);
        var rows = (opts && opts.initialRows) || [];
        var tbody = document.getElementById('tbodyDetails');
        if (tbody) {
            tbody.innerHTML = '';
            if (rows.length > 0) {
                rows.forEach(function (r) { addRow(r.invoiceDtlType || (state.isCktm ? 'DISCOUNT' : 'GOODS'), r); });
            } else if (!opts || opts.addDefaultRow !== false) {
                addRow(state.isCktm ? 'DISCOUNT' : 'GOODS');
            }
        }
        onCurrencyChange();
        recalc();
    }

    function addRow(defaultType, rowData) {
        var tbody = document.getElementById('tbodyDetails');
        if (!tbody) return;
        var idx = tbody.rows.length;
        var tr = document.createElement('tr');
        tr.innerHTML = buildDetailRowHtml(idx, rowData, defaultType);
        tbody.appendChild(tr);
        recalc();
    }

    function removeRow(btn) {
        var tr = btn.closest('tr');
        if (tr) tr.remove();
        reindexRows();
        recalc();
    }

    function reindexRows() {
        Array.from(document.querySelectorAll('#tbodyDetails tr')).forEach(function (tr, idx) {
            tr.querySelectorAll('[name]').forEach(function (el) {
                el.name = el.name.replace(/details\[\d+\]/, 'details[' + idx + ']');
            });
        });
    }

    function syncVat(sel) {
        var opt = sel.options[sel.selectedIndex];
        var rate = opt ? (opt.getAttribute('data-rate') || '0') : '0';
        var hidden = sel.closest('td').querySelector('.dtl-vatrate');
        if (hidden) hidden.value = rate;
        recalc();
    }

    function onLineInput(el) {
        var tr = el.closest('tr');
        if (!tr) return;
        var qty = readNum(tr.querySelector('.dtl-qty'));
        var price = readNum(tr.querySelector('.dtl-price'));
        var discRate = readNum(tr.querySelector('.dtl-discrate'));
        var gross = qty * price;
        var valDisc = round2(gross * discRate / 100);
        tr.querySelector('.dtl-valdisc').value = valDisc;
        tr.querySelector('.dtl-val').value = round2(gross - valDisc);
        recalc();
    }

    function onManualVal(el) {
        recalc();
    }

    function onCurrencyChange() {
        var cEl = document.getElementById('CurrencyCode');
        var rEl = document.getElementById('CurrencyRate');
        if (!cEl || !rEl) return;
        if (cEl.value === 'VND') {
            rEl.value = '1';
            rEl.readOnly = true;
        } else {
            rEl.readOnly = false;
        }
        recalc();
    }

    function recalc() {
        var invTypeEl = document.getElementById('InvoiceType');
        var isHdbh = invTypeEl && (invTypeEl.value === '02GTTT' || invTypeEl.value === '2');
        var giamTruEl = document.getElementById('FlagGiamTru20');
        var isGiamTru = !!(giamTruEl && giamTruEl.checked);
        var currEl = document.getElementById('CurrencyCode');
        var currencyCode = currEl ? currEl.value : 'VND';

        var totalValInvoice = 0, sumFees = 0, sumDiscount = 0, sumTax = 0;
        var vKkknt = 0, vKct = 0, v0 = 0, v5 = 0, t5 = 0, v8 = 0, t8 = 0, v10 = 0, t10 = 0;

        var rows = document.querySelectorAll('#tbodyDetails tr');
        rows.forEach(function (tr) {
            var type = tr.querySelector('.dtl-type').value;
            var vatCode = tr.querySelector('.dtl-vatcode').value;
            var vatRate = isHdbh ? 0 : readNum(tr.querySelector('.dtl-vatrate'));
            var val = readNum(tr.querySelector('.dtl-val'));
            var tax = (type === 'FEES' || type === 'PHI' || type === 'NOTES' || isHdbh) ? 0 : round2(val * vatRate / 100);
            tr.querySelector('.dtl-tax').value = tax;

            function addBucket(v, t) {
                if (vatCode === 'KKKNT') vKkknt += v;
                else if (vatCode === 'VATNULL' || vatCode === 'KCT') vKct += v;
                else if (vatCode === 'VAT0') v0 += v;
                else if (vatCode === 'VAT5') { v5 += v; t5 += t; }
                else if (vatCode === 'VAT8') { v8 += v; t8 += t; }
                else if (vatCode === 'VAT10') { v10 += v; t10 += t; }
            }

            if (type === 'NOTES') {
                // không cộng tổng
            } else if (type === 'FEES' || type === 'PHI') {
                sumFees += val;
            } else if (type === 'DISCOUNT') {
                if (state.isCktm) {
                    // CKTM: cộng DƯƠNG (invoice_CKTM.js:3408-3412, 4503-4508)
                    totalValInvoice += val;
                    sumDiscount += Math.abs(val);
                    sumTax += tax;
                    addBucket(val, tax);
                } else {
                    // HĐ thường: TRỪ (invoice.js:3376-3460, 4477-4483)
                    totalValInvoice -= Math.abs(val);
                    sumDiscount += Math.abs(val);
                    sumTax -= Math.abs(tax);
                    addBucket(-Math.abs(val), -Math.abs(tax));
                }
            } else {
                totalValInvoice += val;
                sumTax += tax;
                addBucket(val, tax);
            }
        });

        if (rows.length > 0) {
            totalValInvoice = round2(totalValInvoice);
            sumFees = round2(sumFees);
            sumDiscount = round2(sumDiscount);
            sumTax = isHdbh ? 0 : round2(sumTax);
            var giamTru = (isHdbh && isGiamTru) ? round2(totalValInvoice * 0.01 * 0.20) : 0;
            var totalPmt = (isHdbh && isGiamTru)
                ? round2(totalValInvoice - giamTru + sumFees)
                : round2(totalValInvoice + sumTax + sumFees);

            setVal('Amount', totalValInvoice);
            setVal('TotalValFees', sumFees);
            setVal('TotalValDiscount', sumDiscount);
            setVal('TotalValVatDisplay', sumTax);
            setVal('TotalGiamTru20', giamTru);
            setVal('TotalValPmt', totalPmt);
            setVal('ValGoodsNotDeclareTax', round2(vKkknt));
            setVal('ValGoodsNotTaxable', round2(vKct));
            setVal('ValGoodsNotChargeTax', round2(v0));
            setVal('ValGoodsVat5', round2(v5));
            setVal('ValVat5', round2(t5));
            setVal('ValGoodsVat8', round2(v8));
            setVal('ValVat8', round2(t8));
            setVal('ValGoodsVat10', round2(v10));
            setVal('ValVat10', round2(t10));
            var wordsEl = document.getElementById('AmountInWords');
            if (wordsEl) wordsEl.value = docSoVietNam(totalPmt, currencyCode);
        }
    }

    function validateForm(isCktm) {
        if (isCktm) {
            var dNo = (document.getElementById('DeclareNo') && document.getElementById('DeclareNo').value || '').trim();
            var dDate = (document.getElementById('DeclareDate') && document.getElementById('DeclareDate').value || '').trim();
            if (!dNo) { alert('Số bảng kê không được trống.'); return false; }
            if (!dDate) { alert('Ngày bảng kê không được trống.'); return false; }
        }
        var mst = (document.getElementById('BuyerMst') && document.getElementById('BuyerMst').value || '').trim();
        var name = (document.getElementById('BuyerName') && document.getElementById('BuyerName').value || '').trim();
        if (mst && !name) { alert('Tên người mua không được bỏ trống khi có MST người mua'); return false; }
        var govId = (document.getElementById('GovId') && document.getElementById('GovId').value || '').trim();
        var govType = (document.getElementById('GovIdType') && document.getElementById('GovIdType').value || '').trim().toUpperCase();
        if (govId) {
            if (!/^[a-zA-Z0-9]+$/.test(govId)) { alert('Số giấy tờ chỉ được chứa chữ và số.'); return false; }
            if (!govType) { alert('Chọn Loại giấy tờ (CCCD/HOCHIEU/MADONVI).'); return false; }
            if (govType === 'CCCD' && govId.length > 12) { alert('CCCD tối đa 12 ký tự.'); return false; }
            if (govType === 'HOCHIEU' && govId.length > 20) { alert('Hộ chiếu tối đa 20 ký tự.'); return false; }
            if (govType === 'MADONVI' && govId.length > 7) { alert('Mã đơn vị tối đa 7 ký tự.'); return false; }
        }
        return true;
    }

    win.tvanInvoice = {
        init: init,
        addRow: addRow,
        removeRow: removeRow,
        reindexRows: reindexRows,
        syncVat: syncVat,
        onLineInput: onLineInput,
        onManualVal: onManualVal,
        onCurrencyChange: onCurrencyChange,
        recalc: recalc,
        validateForm: validateForm
    };
})(window);
