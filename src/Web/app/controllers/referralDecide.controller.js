'use strict';

/**
 * Referral decide workbench — GET/POST api/browse/underwriting/referrals/:id
 */
angular.module('apexApp')
  .controller('ReferralDecideController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var referralId = null;

      vm.referral = null;
      vm.decisionNotes = '';
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';

      vm.back = function () {
        var submissionId = (vm.referral && vm.referral.submissionId) || $stateParams.submissionId;
        if (submissionId) {
          $state.go('app.underwriting.submission', { submissionId: submissionId });
        } else {
          $state.go('app.underwriting.queue');
        }
      };

      vm.refresh = load;

      vm.canDecide = function () {
        if (!vm.referral) { return false; }
        var status = String(vm.referral.status || '').toUpperCase();
        return status === 'PENDING' || status === 'OPEN' || status === 'REFERRED';
      };

      vm.approve = function () {
        decide('APPROVED');
      };

      vm.decline = function () {
        decide('DECLINED');
      };

      load();

      function decide(decision) {
        if (!referralId || vm.isSaving || !vm.canDecide()) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;

        ApiService.post(ACIP_API.BASE_URL + '/browse/underwriting/referrals/' + referralId + '/decide', {
          decision: decision,
          notes: vm.decisionNotes
        })
          .then(function (data) {
            vm.actionSuccess = decision === 'APPROVED'
              ? 'Referral approved.'
              : 'Referral declined.';
            return load().then(function () {
              return data;
            });
          })
          .catch(function (err) {
            vm.actionError = extractError(err) || 'Unable to save decision.';
          })
          .finally(function () {
            vm.isSaving = false;
          });
      }

      function load() {
        vm.isLoading = true;
        vm.error = null;
        referralId = $stateParams.referralId;
        if (!referralId) {
          vm.error = 'Missing referral id.';
          vm.isLoading = false;
          return;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/underwriting/referrals/' + referralId)
          .then(function (data) {
            vm.referral = data || null;
            vm.dataSource = vm.referral ? 'database' : 'empty';
            if (!vm.referral) {
              vm.error = 'Referral not found.';
            } else if (!vm.decisionNotes && vm.referral.notes) {
              vm.decisionNotes = '';
            }
          })
          .catch(function (err) {
            vm.referral = null;
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load referral.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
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
