'use strict';

/**
 * Invoice detail — lifecycle actions + record payment
 */
angular.module('apexApp')
  .controller('InvoiceDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;

      vm.invoice = null;
      vm.lines = [];
      vm.payments = [];
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showPaymentForm = false;
      vm.paymentForm = {
        paymentAmount: null,
        paymentMethodCode: 'ACH',
        paymentDate: new Date(),
        referenceNumber: '',
        statusCode: 'Posted'
      };
      vm.paymentMethods = ['ACH', 'Check', 'Wire', 'CreditCard', 'Cash'];

      vm.back = function () {
        $state.go('app.billing.invoices');
      };

      vm.refresh = load;
      vm.goPayments = function () { $state.go('app.billing.payments'); };
      vm.goAging = function () { $state.go('app.billing.aging'); };

      vm.canPost = function () {
        var s = statusOf();
        return s === 'Draft' || s === 'Open';
      };
      vm.canSend = function () {
        var s = statusOf();
        return s === 'Draft' || s === 'Posted' || s === 'Open';
      };
      vm.canMarkOverdue = function () {
        var s = statusOf();
        return s && s !== 'Paid' && s !== 'Cancelled' && s !== 'Void' && s !== 'Overdue'
          && Number(vm.invoice.balanceDue) > 0;
      };
      vm.canRecordPayment = function () {
        var s = statusOf();
        return s && s !== 'Paid' && s !== 'Cancelled' && s !== 'Void'
          && Number(vm.invoice.balanceDue) > 0;
      };

      vm.setStatus = function (statusCode) {
        if (!vm.invoice || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.put(ACIP_API.BASE_URL + '/browse/invoices/' + vm.invoice.id + '/status', {
          statusCode: statusCode
        })
          .then(function () {
            vm.actionSuccess = 'Invoice status set to ' + statusCode + '.';
            return load();
          })
          .catch(function (err) {
            vm.actionError = extractError(err) || 'Unable to update invoice status.';
          })
          .finally(function () { vm.isSaving = false; });
      };

      vm.togglePaymentForm = function () {
        vm.showPaymentForm = !vm.showPaymentForm;
        vm.actionError = null;
        if (vm.showPaymentForm && vm.invoice) {
          vm.paymentForm.paymentAmount = Number(vm.invoice.balanceDue) || null;
          vm.paymentForm.paymentDate = new Date();
        }
      };

      vm.recordPayment = function () {
        if (!vm.invoice || vm.isSaving) { return; }
        var amount = Number(vm.paymentForm.paymentAmount);
        if (!(amount > 0)) {
          vm.actionError = 'Enter a payment amount greater than zero.';
          return;
        }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/payments/record', {
          invoiceId: vm.invoice.id,
          customerId: vm.invoice.customerId,
          paymentAmount: amount,
          paymentMethodCode: vm.paymentForm.paymentMethodCode,
          paymentDate: formatDate(vm.paymentForm.paymentDate),
          referenceNumber: vm.paymentForm.referenceNumber || null,
          statusCode: vm.paymentForm.statusCode || 'Posted'
        })
          .then(function (data) {
            vm.showPaymentForm = false;
            vm.actionSuccess = data && data.paymentNumber
              ? ('Payment ' + data.paymentNumber + ' recorded.')
              : 'Payment recorded.';
            return load();
          })
          .catch(function (err) {
            vm.actionError = extractError(err) || 'Unable to record payment.';
          })
          .finally(function () { vm.isSaving = false; });
      };

      load();

      function statusOf() {
        return vm.invoice && vm.invoice.status ? String(vm.invoice.status) : '';
      }

      function load() {
        vm.isLoading = true;
        vm.error = null;
        var id = $stateParams.invoiceId;
        if (!id) {
          vm.error = 'Missing invoice id.';
          vm.isLoading = false;
          return;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/invoices/' + id)
          .then(function (data) {
            vm.invoice = (data && data.invoice) || null;
            vm.lines = (data && data.lines) || [];
            vm.payments = (data && data.payments) || [];
            vm.dataSource = vm.invoice ? 'database' : 'empty';
            if (!vm.invoice) {
              vm.error = 'Invoice not found.';
            }
          })
          .catch(function (err) {
            vm.invoice = null;
            vm.lines = [];
            vm.payments = [];
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load invoice.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
      }

      function formatDate(value) {
        if (!value) { return null; }
        if (typeof value === 'string') { return value; }
        var d = value instanceof Date ? value : new Date(value);
        if (isNaN(d.getTime())) { return null; }
        var m = d.getMonth() + 1;
        var day = d.getDate();
        return d.getFullYear() + '-' + (m < 10 ? '0' : '') + m + '-' + (day < 10 ? '0' : '') + day;
      }

      function extractError(err) {
        if (!err) { return null; }
        if (err.message) { return err.message; }
        if (err.error) { return err.error; }
        if (err.data && err.data.error) { return err.data.error; }
        return null;
      }
    }
  ]);
