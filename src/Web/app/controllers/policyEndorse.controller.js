'use strict';

angular.module('apexApp')
  .controller('PolicyEndorseController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var policyId = $stateParams.policyId;

      vm.policy = null;
      vm.form = {
        description: '',
        premiumChange: 0,
        effectiveDate: formatDate(new Date())
      };
      vm.isLoading = true;
      vm.isSubmitting = false;
      vm.error = null;

      vm.back = function () {
        $state.go('app.policies.detail', { policyId: policyId });
      };

      vm.submit = function () {
        vm.error = null;
        if (!(vm.form.description || '').trim()) {
          vm.error = 'Description is required.';
          return;
        }
        vm.isSubmitting = true;
        ApiService.post(ACIP_API.BASE_URL + '/browse/policies/' + policyId + '/endorse', {
          description: vm.form.description,
          premiumChange: Number(vm.form.premiumChange || 0),
          effectiveDate: vm.form.effectiveDate
        })
          .then(function () {
            $state.go('app.policies.detail', { policyId: policyId }, { reload: true });
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to endorse policy.';
          })
          .finally(function () {
            vm.isSubmitting = false;
          });
      };

      ApiService.get(ACIP_API.BASE_URL + '/browse/policies/' + policyId)
        .then(function (data) {
          vm.policy = (data && data.policy) || null;
          if (!vm.policy) { vm.error = 'Policy not found.'; }
        })
        .catch(function (err) {
          vm.error = (err && err.message) || 'Unable to load policy.';
        })
        .finally(function () {
          vm.isLoading = false;
        });

      function formatDate(d) {
        var mm = String(d.getMonth() + 1);
        if (mm.length < 2) { mm = '0' + mm; }
        var dd = String(d.getDate());
        if (dd.length < 2) { dd = '0' + dd; }
        return d.getFullYear() + '-' + mm + '-' + dd;
      }
    }
  ]);
