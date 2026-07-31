'use strict';

/**
 * New Claim (FNOL) intake form — creates a claim in LocalDB.
 */
angular.module('apexApp')
  .controller('ClaimCreateController', [
    '$state',
    '$timeout',
    'ApiService',
    'ACIP_API',
    function ($state, $timeout, ApiService, ACIP_API) {
      var vm = this;
      var searchTimer = null;

      vm.form = {
        policyId: null,
        policyNumber: '',
        customerId: null,
        customerName: '',
        customerDisplay: '',
        claimTypeCode: 'Property',
        lossDate: formatDateInput(daysAgo(1)),
        reportedDate: formatDateInput(new Date()),
        lossLocation: '',
        lossDescription: '',
        initialReserve: 2500,
        reportedBy: ''
      };

      vm.claimTypes = [
        'Property',
        'Auto',
        'Liability',
        'WorkersComp',
        'Umbrella',
        'Other'
      ];

      vm.policyQuery = '';
      vm.policyResults = [];
      vm.isSearchingPolicies = false;
      vm.isSubmitting = false;
      vm.error = null;
      vm.success = null;

      vm.back = function () {
        $state.go('app.claims.list');
      };

      vm.searchPolicies = function () {
        if (searchTimer) {
          $timeout.cancel(searchTimer);
        }
        searchTimer = $timeout(function () {
          doPolicySearch();
        }, 300);
      };

      vm.selectPolicy = function (row) {
        if (!row) { return; }
        vm.form.policyId = row.id;
        vm.form.policyNumber = row.policyNumber;
        vm.form.customerId = row.customerId || null;
        vm.form.customerName = row.customerName || '';
        vm.form.customerDisplay = formatCustomerDisplay(vm.form.customerName, vm.form.customerId);
        vm.policyQuery = row.policyNumber + ' — ' + (row.customerName || '');
        vm.policyResults = [];
        vm.error = null;
      };

      vm.clearPolicy = function () {
        vm.form.policyId = null;
        vm.form.policyNumber = '';
        vm.form.customerId = null;
        vm.form.customerName = '';
        vm.form.customerDisplay = '';
        vm.policyQuery = '';
        vm.policyResults = [];
      };

      vm.submit = function () {
        vm.error = null;
        vm.success = null;

        if (!vm.form.policyId) {
          vm.error = 'Select a policy before submitting.';
          return;
        }
        if (!vm.form.lossDescription || !String(vm.form.lossDescription).trim()) {
          vm.error = 'Loss description is required.';
          return;
        }

        vm.isSubmitting = true;
        var payload = {
          policyId: vm.form.policyId,
          customerId: vm.form.customerId || null,
          claimTypeCode: vm.form.claimTypeCode,
          lossDate: vm.form.lossDate,
          reportedDate: vm.form.reportedDate,
          lossDescription: vm.form.lossDescription,
          lossLocation: vm.form.lossLocation,
          initialReserve: Number(vm.form.initialReserve) || 0,
          reportedBy: vm.form.reportedBy
        };

        ApiService.post(ACIP_API.BASE_URL + '/browse/claims', payload)
          .then(function (created) {
            vm.success = 'Claim ' + (created.claimNumber || created.id) + ' created.';
            $timeout(function () {
              $state.go('app.claims.detail', { claimId: created.id });
            }, 400);
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create claim.';
          })
          .finally(function () {
            vm.isSubmitting = false;
          });
      };

      function doPolicySearch() {
        var q = (vm.policyQuery || '').trim();
        if (q.length < 2) {
          vm.policyResults = [];
          return;
        }

        vm.isSearchingPolicies = true;
        ApiService.get(ACIP_API.BASE_URL + '/browse/policies', {
          params: { q: q, page: 1, pageSize: 15 }
        })
          .then(function (data) {
            vm.policyResults = (data && data.items) || [];
          })
          .catch(function () {
            vm.policyResults = [];
          })
          .finally(function () {
            vm.isSearchingPolicies = false;
          });
      }

      function formatCustomerDisplay(name, id) {
        if (!name && !id) { return ''; }
        if (name && id) { return name + ' (#' + id + ')'; }
        return name || ('Customer #' + id);
      }

      function daysAgo(n) {
        var d = new Date();
        d.setDate(d.getDate() - n);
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
