'use strict';

angular.module('apexApp')
  .controller('PolicyCompareController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;

      vm.leftId = $stateParams.leftId ? String($stateParams.leftId) : '';
      vm.rightId = $stateParams.rightId ? String($stateParams.rightId) : '';
      vm.left = null;
      vm.right = null;
      vm.diffRows = [];
      vm.isLoading = false;
      vm.error = null;

      vm.back = function () {
        if (vm.leftId) {
          $state.go('app.policies.detail', { policyId: vm.leftId });
        } else {
          $state.go('app.policies.list');
        }
      };

      vm.compare = function () {
        vm.error = null;
        vm.left = null;
        vm.right = null;
        vm.diffRows = [];
        if (!vm.leftId || !vm.rightId) {
          vm.error = 'Enter both policy ids.';
          return;
        }
        vm.isLoading = true;
        ApiService.get(ACIP_API.BASE_URL + '/browse/policies/compare', {
          params: { leftId: Number(vm.leftId), rightId: Number(vm.rightId) }
        })
          .then(function (data) {
            vm.left = (data && data.left) || null;
            vm.right = (data && data.right) || null;
            if (!vm.left || !vm.right) {
              vm.error = 'One or both policies were not found.';
              return;
            }
            vm.diffRows = buildDiff(vm.left, vm.right);
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to compare policies.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
      };

      if (vm.leftId && vm.rightId) {
        vm.compare();
      }

      function buildDiff(left, right) {
        var fields = [
          { key: 'policyNumber', label: 'Policy #' },
          { key: 'status', label: 'Status' },
          { key: 'customerName', label: 'Customer' },
          { key: 'brokerName', label: 'Broker' },
          { key: 'productName', label: 'Product' },
          { key: 'productCode', label: 'Product code' },
          { key: 'billingFrequency', label: 'Billing' },
          { key: 'currencyCode', label: 'Currency' },
          { key: 'writtenPremium', label: 'Written premium', currency: true },
          { key: 'annualPremium', label: 'Annual premium', currency: true },
          { key: 'effectiveDate', label: 'Effective', date: true },
          { key: 'expirationDate', label: 'Expiration', date: true }
        ];
        return fields.map(function (f) {
          var lv = left[f.key];
          var rv = right[f.key];
          return {
            label: f.label,
            left: formatVal(lv, f),
            right: formatVal(rv, f),
            changed: String(lv) !== String(rv)
          };
        });
      }

      function formatVal(v, f) {
        if (v == null || v === '') { return '—'; }
        if (f.currency) { return '$' + Number(v).toFixed(2); }
        if (f.date) {
          var d = new Date(v);
          if (!isNaN(d.getTime())) {
            return (d.getMonth() + 1) + '/' + d.getDate() + '/' + d.getFullYear();
          }
        }
        return String(v);
      }
    }
  ]);
