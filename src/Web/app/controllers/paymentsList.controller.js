'use strict';

/**
 * Billing payment history — LocalDB via api/browse/payments
 */
angular.module('apexApp')
  .controller('PaymentsListController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.statusFilter = 'ALL';
      vm.fromDate = '';
      vm.toDate = '';
      vm.statusOptions = ['Posted', 'Cleared', 'Applied', 'Pending', 'Received', 'Processing', 'Void', 'Voided', 'Failed'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.showRecordForm = false;
      vm.isSaving = false;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.openInvoices = [];
      vm.recordForm = {
        invoiceId: null,
        paymentAmount: null,
        paymentMethodCode: 'ACH',
        paymentDate: new Date(),
        referenceNumber: ''
      };
      vm.paymentMethods = ['ACH', 'Check', 'Wire', 'CreditCard', 'Cash'];

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.openInvoice = openInvoice;
      vm.openCustomer = openCustomer;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;
      vm.goInvoices = function () { $state.go('app.billing.invoices'); };
      vm.toggleRecordForm = toggleRecordForm;
      vm.onInvoicePicked = onInvoicePicked;
      vm.recordPayment = recordPayment;

      refresh();

      function toggleRecordForm() {
        vm.showRecordForm = !vm.showRecordForm;
        vm.actionError = null;
        vm.actionSuccess = null;
        if (vm.showRecordForm) {
          loadOpenInvoices();
        }
      }

      function loadOpenInvoices() {
        ApiService.get(ACIP_API.BASE_URL + '/browse/invoices', {
          params: { page: 1, pageSize: 100 }
        }).then(function (data) {
          var items = (data && data.items) || [];
          vm.openInvoices = items.filter(function (i) {
            return Number(i.balanceDue) > 0
              && ['Paid', 'Cancelled', 'Void', 'WrittenOff'].indexOf(i.status) < 0;
          });
        }).catch(function () {
          vm.openInvoices = [];
        });
      }

      function onInvoicePicked() {
        var inv = null;
        for (var i = 0; i < vm.openInvoices.length; i++) {
          if (String(vm.openInvoices[i].id) === String(vm.recordForm.invoiceId)) {
            inv = vm.openInvoices[i];
            break;
          }
        }
        if (inv) {
          vm.recordForm.paymentAmount = Number(inv.balanceDue);
        }
      }

      function recordPayment() {
        if (vm.isSaving) { return; }
        var amount = Number(vm.recordForm.paymentAmount);
        if (!vm.recordForm.invoiceId) {
          vm.actionError = 'Select an invoice.';
          return;
        }
        if (!(amount > 0)) {
          vm.actionError = 'Enter a payment amount greater than zero.';
          return;
        }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/payments/record', {
          invoiceId: Number(vm.recordForm.invoiceId),
          paymentAmount: amount,
          paymentMethodCode: vm.recordForm.paymentMethodCode,
          paymentDate: formatDateParam(vm.recordForm.paymentDate),
          referenceNumber: vm.recordForm.referenceNumber || null,
          statusCode: 'Posted'
        })
          .then(function (data) {
            vm.showRecordForm = false;
            vm.actionSuccess = data && data.paymentNumber
              ? ('Payment ' + data.paymentNumber + ' recorded.')
              : 'Payment recorded.';
            return refresh();
          })
          .catch(function (err) {
            vm.actionError = (err && (err.message || err.error)) || 'Unable to record payment.';
          })
          .finally(function () { vm.isSaving = false; });
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }
        if (vm.fromDate) { params.fromDate = formatDateParam(vm.fromDate); }
        if (vm.toDate) { params.toDate = formatDateParam(vm.toDate); }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/payments', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.dataSource = vm.items.length ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load payments — ' + err.message)
              : 'Unable to load payments.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.page = 1;
        refresh();
      }

      function setPageSize(size) {
        size = parseInt(size, 10);
        if ([50, 100, 200].indexOf(size) < 0) {
          size = 50;
        }
        vm.pageSize = size;
        vm.page = 1;
        return refresh();
      }

      function openInvoice(row) {
        if (row && row.invoiceId) {
          $state.go('app.billing.invoiceDetail', { invoiceId: row.invoiceId });
        }
      }

      function openCustomer(row) {
        if (row && row.customerId) {
          $state.go('app.workbench.record', { type: 'customer', id: row.customerId, tab: 'overview' });
        }
      }

      function nextPage() {
        if (vm.page * vm.pageSize >= vm.total) { return; }
        vm.page += 1;
        refresh();
      }

      function prevPage() {
        if (vm.page <= 1) { return; }
        vm.page -= 1;
        refresh();
      }

      function formatDateParam(value) {
        if (!value) { return null; }
        if (typeof value === 'string') { return value; }
        var d = new Date(value);
        if (isNaN(d.getTime())) { return null; }
        var m = d.getMonth() + 1;
        var day = d.getDate();
        return d.getFullYear() + '-' + (m < 10 ? '0' : '') + m + '-' + (day < 10 ? '0' : '') + day;
      }
    }
  ]);
