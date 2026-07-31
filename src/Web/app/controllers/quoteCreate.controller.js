'use strict';

/**
 * New Broker Quote intake form.
 */
angular.module('apexApp')
  .controller('QuoteCreateController', [
    '$state',
    '$stateParams',
    '$timeout',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, $timeout, ApiService, ACIP_API) {
      var vm = this;
      var customerTimer = null;
      var brokerTimer = null;

      vm.form = {
        customerId: null,
        customerDisplay: '',
        brokerId: null,
        brokerDisplay: '',
        productId: '',
        quotedPremium: null,
        effectiveDate: formatDateInput(daysFromNow(30)),
        expirationDate: formatDateInput(daysFromNow(395)),
        quoteValidUntil: formatDateInput(daysFromNow(30)),
        riskLocation: '',
        stateCode: '',
        notes: ''
      };

      vm.products = [];
      vm.customerQuery = '';
      vm.brokerQuery = '';
      vm.customerResults = [];
      vm.brokerResults = [];
      vm.isSearchingCustomers = false;
      vm.isSearchingBrokers = false;
      vm.isLoadingLookups = false;
      vm.isSubmitting = false;
      vm.error = null;
      vm.success = null;
      vm.backLabel = 'Back to Broker';

      vm.back = function () {
        $state.go('app.dashboard.broker', {}, { reload: true });
      };

      vm.searchCustomers = function () {
        if (customerTimer) { $timeout.cancel(customerTimer); }
        customerTimer = $timeout(doCustomerSearch, 300);
      };

      vm.searchBrokers = function () {
        if (brokerTimer) { $timeout.cancel(brokerTimer); }
        brokerTimer = $timeout(doBrokerSearch, 300);
      };

      vm.selectCustomer = function (row) {
        if (!row) { return; }
        vm.form.customerId = row.id;
        vm.form.customerDisplay = (row.legalName || row.name || '') +
          (row.customerNumber || row.number ? ' (' + (row.customerNumber || row.number) + ')' : '');
        vm.customerQuery = vm.form.customerDisplay;
        vm.customerResults = [];
        if (row.primaryBrokerId && !vm.form.brokerId) {
          vm.form.brokerId = row.primaryBrokerId;
          vm.form.brokerDisplay = row.brokerName || ('Broker #' + row.primaryBrokerId);
          vm.brokerQuery = vm.form.brokerDisplay;
        }
        vm.error = null;
      };

      vm.clearCustomer = function () {
        vm.form.customerId = null;
        vm.form.customerDisplay = '';
        vm.customerQuery = '';
        vm.customerResults = [];
      };

      vm.selectBroker = function (row) {
        if (!row) { return; }
        vm.form.brokerId = row.id;
        vm.form.brokerDisplay = (row.legalName || row.brokerName || '') +
          (row.brokerCode ? ' (' + row.brokerCode + ')' : '');
        vm.brokerQuery = vm.form.brokerDisplay;
        vm.brokerResults = [];
      };

      vm.clearBroker = function () {
        vm.form.brokerId = null;
        vm.form.brokerDisplay = '';
        vm.brokerQuery = '';
        vm.brokerResults = [];
      };

      vm.submit = function () {
        vm.error = null;
        vm.success = null;

        if (!vm.form.customerId) {
          vm.error = 'Select a customer before submitting.';
          return;
        }
        if (!vm.form.productId) {
          vm.error = 'Select a product before submitting.';
          return;
        }
        if (vm.form.quotedPremium == null || vm.form.quotedPremium === '' || Number(vm.form.quotedPremium) < 0) {
          vm.error = 'Enter a quoted premium (0 or greater).';
          return;
        }
        if (!vm.form.effectiveDate) {
          vm.error = 'Effective date is required.';
          return;
        }

        vm.isSubmitting = true;
        var payload = {
          customerId: Number(vm.form.customerId),
          brokerId: vm.form.brokerId ? Number(vm.form.brokerId) : null,
          productId: Number(vm.form.productId),
          quotedPremium: Number(vm.form.quotedPremium),
          effectiveDate: vm.form.effectiveDate,
          expirationDate: vm.form.expirationDate || null,
          quoteValidUntil: vm.form.quoteValidUntil || null,
          notes: vm.form.notes,
          riskLocation: vm.form.riskLocation,
          stateCode: vm.form.stateCode
        };

        ApiService.post(ACIP_API.BASE_URL + '/dashboard/broker/quotes', payload)
          .then(function (created) {
            vm.success = 'Quote ' + (created.quoteNumber || created.id) + ' created.';
            $timeout(function () {
              vm.back();
            }, 500);
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create quote.';
          })
          .finally(function () {
            vm.isSubmitting = false;
          });
      };

      loadLookups();
      prefillsFromParams();

      function prefillsFromParams() {
        var brokerId = $stateParams.brokerId ? Number($stateParams.brokerId) : null;
        if (!brokerId) { return; }
        vm.form.brokerId = brokerId;
        var name = $stateParams.brokerName || '';
        var code = $stateParams.brokerCode || '';
        if (name || code) {
          vm.form.brokerDisplay = name + (code ? ' (' + code + ')' : '');
          vm.brokerQuery = vm.form.brokerDisplay;
          return;
        }
        vm.form.brokerDisplay = 'Broker #' + brokerId;
        vm.brokerQuery = vm.form.brokerDisplay;
      }

      function loadLookups() {
        vm.isLoadingLookups = true;
        ApiService.get(ACIP_API.BASE_URL + '/browse/products')
          .then(function (data) {
            vm.products = (data && data.items) || [];
          })
          .catch(function () { vm.products = []; })
          .finally(function () {
            vm.isLoadingLookups = false;
          });
      }

      function doCustomerSearch() {
        var q = (vm.customerQuery || '').trim();
        if (q.length < 2 || vm.form.customerId) {
          vm.customerResults = [];
          return;
        }
        vm.isSearchingCustomers = true;
        ApiService.get(ACIP_API.BASE_URL + '/customerViews', { params: { q: q, page: 1, pageSize: 15 } })
          .then(function (data) {
            vm.customerResults = (data && data.items) || [];
          })
          .catch(function () { vm.customerResults = []; })
          .finally(function () { vm.isSearchingCustomers = false; });
      }

      function doBrokerSearch() {
        var q = (vm.brokerQuery || '').trim();
        if (q.length < 2 || vm.form.brokerId) {
          vm.brokerResults = [];
          return;
        }
        vm.isSearchingBrokers = true;
        ApiService.get(ACIP_API.BASE_URL + '/brokerViews', { params: { q: q, page: 1, pageSize: 15 } })
          .then(function (data) {
            vm.brokerResults = (data && data.items) || [];
          })
          .catch(function () { vm.brokerResults = []; })
          .finally(function () { vm.isSearchingBrokers = false; });
      }

      function daysFromNow(n) {
        var d = new Date();
        d.setDate(d.getDate() + n);
        return d;
      }

      function formatDateInput(d) {
        if (!d) { return ''; }
        var dt = (d instanceof Date) ? d : new Date(d);
        if (isNaN(dt.getTime())) { return ''; }
        var yyyy = dt.getFullYear();
        var mm = String(dt.getMonth() + 1);
        if (mm.length < 2) { mm = '0' + mm; }
        var dd = String(dt.getDate());
        if (dd.length < 2) { dd = '0' + dd; }
        return yyyy + '-' + mm + '-' + dd;
      }
    }
  ]);
