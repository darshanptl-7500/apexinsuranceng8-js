'use strict';

/**
 * Policy detail workbench — LocalDB-backed via api/browse/policies/:id
 */
angular.module('apexApp')
  .controller('PolicyDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var policyId = null;

      vm.policy = null;
      vm.coverages = [];
      vm.versions = [];
      vm.claims = [];
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showRenew = false;
      vm.showCancel = false;

      vm.renewForm = { newEffectiveDate: '', newExpirationDate: '', renewalPremium: null };
      vm.cancelForm = { cancellationDate: '', reason: '' };

      vm.back = function () {
        $state.go('app.policies.list');
      };

      vm.refresh = load;

      vm.openCustomer = function () {
        if (vm.policy && vm.policy.customerId) {
          $state.go('app.customers.detail', { customerId: vm.policy.customerId });
        }
      };

      vm.openBroker = function () {
        if (vm.policy && vm.policy.brokerId) {
          $state.go('app.brokers.detail', { brokerId: vm.policy.brokerId });
        }
      };

      vm.openClaim = function (claimId) {
        if (claimId) {
          $state.go('app.claims.detail', { claimId: claimId });
        }
      };

      vm.goEndorse = function () {
        if (policyId) {
          $state.go('app.policies.endorse', { policyId: policyId });
        }
      };

      vm.goCompare = function () {
        if (policyId) {
          $state.go('app.policies.compare', { leftId: policyId });
        }
      };

      vm.isCancelled = function () {
        if (!vm.policy) { return false; }
        var s = (vm.policy.status || '').toLowerCase();
        return s === 'cancelled' || s === 'canceled';
      };

      vm.isActiveLike = function () {
        if (!vm.policy) { return false; }
        var s = (vm.policy.status || '').toLowerCase();
        return s === 'active' || s === 'inforce' || s === 'bound' || s === 'pending';
      };

      vm.renew = function () {
        postAction('/renew', {
          newEffectiveDate: vm.renewForm.newEffectiveDate || null,
          newExpirationDate: vm.renewForm.newExpirationDate || null,
          renewalPremium: vm.renewForm.renewalPremium != null ? Number(vm.renewForm.renewalPremium) : null
        }, function () {
          vm.showRenew = false;
          vm.actionSuccess = 'Policy renewed.';
        });
      };

      vm.cancel = function () {
        postAction('/cancel', {
          cancellationDate: vm.cancelForm.cancellationDate || null,
          reason: vm.cancelForm.reason
        }, function () {
          vm.showCancel = false;
          vm.actionSuccess = 'Policy cancelled.';
        });
      };

      vm.reinstate = function () {
        postAction('/reinstate', {}, function () {
          vm.actionSuccess = 'Policy reinstated.';
        });
      };

      load();

      function postAction(suffix, payload, onOk) {
        if (!policyId || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/policies/' + policyId + suffix, payload)
          .then(function () {
            if (onOk) { onOk(); }
            return load();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) || 'Unable to update policy.';
          })
          .finally(function () {
            vm.isSaving = false;
          });
      }

      function load() {
        vm.isLoading = true;
        vm.error = null;
        policyId = $stateParams.policyId;
        if (!policyId) {
          vm.error = 'Missing policy id.';
          vm.isLoading = false;
          return;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/policies/' + policyId)
          .then(function (data) {
            vm.policy = (data && data.policy) || null;
            vm.coverages = (data && data.coverages) || [];
            vm.versions = (data && data.versions) || [];
            vm.claims = (data && data.claims) || [];
            vm.dataSource = vm.policy ? 'database' : 'empty';
            if (!vm.policy) {
              vm.error = 'Policy not found.';
            } else {
              prefills();
            }
          })
          .catch(function (err) {
            vm.policy = null;
            vm.coverages = [];
            vm.versions = [];
            vm.claims = [];
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load policy.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
      }

      function prefills() {
        var exp = vm.policy.expirationDate ? new Date(vm.policy.expirationDate) : new Date();
        var newEff = formatDate(exp);
        var newExpDate = new Date(exp.getTime());
        newExpDate.setFullYear(newExpDate.getFullYear() + 1);
        vm.renewForm.newEffectiveDate = newEff;
        vm.renewForm.newExpirationDate = formatDate(newExpDate);
        vm.renewForm.renewalPremium = vm.policy.writtenPremium;
        vm.cancelForm.cancellationDate = formatDate(new Date());
        vm.cancelForm.reason = vm.cancelForm.reason || 'Insured request';
      }

      function formatDate(d) {
        if (!(d instanceof Date) || isNaN(d.getTime())) { return ''; }
        var mm = String(d.getMonth() + 1);
        if (mm.length < 2) { mm = '0' + mm; }
        var dd = String(d.getDate());
        if (dd.length < 2) { dd = '0' + dd; }
        return d.getFullYear() + '-' + mm + '-' + dd;
      }
    }
  ]);
