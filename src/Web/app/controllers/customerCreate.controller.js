'use strict';

/**
 * New Customer intake form.
 */
angular.module('apexApp')
  .controller('CustomerCreateController', [
    '$state',
    '$timeout',
    'ApiService',
    'ACIP_API',
    function ($state, $timeout, ApiService, ACIP_API) {
      var vm = this;
      var brokerTimer = null;

      vm.form = {
        legalName: '',
        dbaName: '',
        customerTypeCode: 'Commercial',
        statusCode: 'Prospect',
        industryCode: '',
        naicsCode: '',
        taxId: '',
        annualRevenue: null,
        employeeCount: null,
        yearsInBusiness: null,
        creditRating: '',
        primaryBrokerId: null,
        brokerDisplay: '',
        addressLine1: '',
        addressLine2: '',
        city: '',
        stateCode: '',
        postalCode: ''
      };

      vm.customerTypes = ['Commercial', 'Individual', 'Government', 'NonProfit'];
      // Create-time: Prospect (default) or Active. Suspended is a later lifecycle action.
      vm.statuses = ['Prospect', 'Active'];
      vm.brokerQuery = '';
      vm.brokerResults = [];
      vm.isSearchingBrokers = false;
      vm.isSubmitting = false;
      vm.error = null;
      vm.success = null;

      vm.back = function () {
        $state.go('app.customers.list', {}, { reload: true });
      };

      vm.searchBrokers = function () {
        if (brokerTimer) { $timeout.cancel(brokerTimer); }
        brokerTimer = $timeout(doBrokerSearch, 300);
      };

      vm.selectBroker = function (row) {
        if (!row) { return; }
        vm.form.primaryBrokerId = row.id;
        vm.form.brokerDisplay = (row.legalName || '') +
          (row.brokerCode ? ' (' + row.brokerCode + ')' : '');
        vm.brokerQuery = vm.form.brokerDisplay;
        vm.brokerResults = [];
      };

      vm.clearBroker = function () {
        vm.form.primaryBrokerId = null;
        vm.form.brokerDisplay = '';
        vm.brokerQuery = '';
        vm.brokerResults = [];
      };

      vm.submit = function () {
        vm.error = null;
        vm.success = null;

        if (!(vm.form.legalName || '').trim()) {
          vm.error = 'Legal name is required.';
          return;
        }

        var hasAnyAddress = !!(vm.form.addressLine1 || vm.form.city || vm.form.stateCode || vm.form.postalCode);
        if (hasAnyAddress) {
          if (!(vm.form.addressLine1 || '').trim() || !(vm.form.city || '').trim()
              || !(vm.form.stateCode || '').trim() || !(vm.form.postalCode || '').trim()) {
            vm.error = 'If entering an address, line 1, city, state, and postal code are all required.';
            return;
          }
        }

        vm.isSubmitting = true;
        var payload = {
          legalName: vm.form.legalName.trim(),
          dbaName: vm.form.dbaName,
          customerTypeCode: vm.form.customerTypeCode,
          statusCode: vm.form.statusCode,
          industryCode: vm.form.industryCode,
          naicsCode: vm.form.naicsCode,
          taxId: vm.form.taxId,
          annualRevenue: vm.form.annualRevenue != null ? Number(vm.form.annualRevenue) : null,
          employeeCount: vm.form.employeeCount != null ? Number(vm.form.employeeCount) : null,
          yearsInBusiness: vm.form.yearsInBusiness != null ? Number(vm.form.yearsInBusiness) : null,
          creditRating: vm.form.creditRating,
          primaryBrokerId: vm.form.primaryBrokerId ? Number(vm.form.primaryBrokerId) : null,
          addressLine1: vm.form.addressLine1,
          addressLine2: vm.form.addressLine2,
          city: vm.form.city,
          stateCode: vm.form.stateCode,
          postalCode: vm.form.postalCode
        };

        ApiService.post(ACIP_API.BASE_URL + '/browse/customers', payload)
          .then(function (created) {
            vm.success = 'Customer ' + (created.customerNumber || created.id) + ' created.';
            $timeout(function () {
              if (created && created.id) {
                $state.go('app.customers.detail', { customerId: created.id });
              } else {
                vm.back();
              }
            }, 400);
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create customer.';
          })
          .finally(function () {
            vm.isSubmitting = false;
          });
      };

      function doBrokerSearch() {
        var q = (vm.brokerQuery || '').trim();
        if (q.length < 2 || vm.form.primaryBrokerId) {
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
    }
  ]);
