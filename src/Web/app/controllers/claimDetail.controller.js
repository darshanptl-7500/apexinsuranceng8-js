'use strict';

/**
 * Claim detail workbench — LocalDB-backed via api/browse/claims/:id
 */
angular.module('apexApp')
  .controller('ClaimDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var claimId = null;

      vm.claim = null;
      vm.reserves = [];
      vm.payments = [];
      vm.events = [];
      vm.recoveries = [];
      vm.litigation = [];
      vm.fraudReviews = [];
      vm.fraudFlag = false;
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showForms = {
        reserve: false,
        payment: false,
        event: false,
        recovery: false,
        litigation: false,
        fraud: false
      };

      vm.reserveForm = { reserveTypeCode: 'Indemnity', reserveAmount: null, reasonCode: '', effectiveDate: today() };
      vm.paymentForm = { payeeName: '', paymentTypeCode: 'Check', paymentAmount: null, paymentDate: today(), checkNumber: '', statusCode: 'Posted' };
      vm.eventForm = { eventTypeCode: 'Note', eventDescription: '', eventDate: '' };
      vm.recoveryForm = { recoveryTypeCode: 'Subrogation', recoveryAmount: null, recoveryDate: today(), sourceDescription: '', statusCode: 'Open' };
      vm.litigationForm = { caseNumber: '', courtName: '', attorneyName: '', litigationStatusCode: 'Open', filedDate: today(), trialDate: '', settlementAmount: null };
      vm.fraudForm = { reviewStatusCode: 'Flagged', riskScore: null, reviewNotes: '' };

      vm.reserveTypes = ['Indemnity', 'Expense', 'Medical', 'ALA'];
      vm.paymentTypes = ['Check', 'ACH', 'Wire', 'Draft'];
      vm.eventTypes = ['Note', 'Status', 'Contact', 'Investigation', 'Diary'];
      vm.recoveryTypes = ['Subrogation', 'Salvage', 'Reinsurance', 'Other'];
      vm.litigationStatuses = ['Open', 'Discovery', 'Trial', 'Settled', 'Closed'];
      vm.fraudStatuses = ['Flagged', 'UnderReview', 'Confirmed', 'Cleared'];

      vm.back = function () {
        $state.go('app.claims.list');
      };

      vm.refresh = load;

      vm.toggleForm = function (name) {
        vm.showForms[name] = !vm.showForms[name];
        vm.actionError = null;
        vm.actionSuccess = null;
      };

      vm.openCustomer = function () {
        if (vm.claim && vm.claim.customerId) {
          $state.go('app.customers.detail', { customerId: vm.claim.customerId });
        }
      };

      vm.openPolicy = function () {
        if (vm.claim && vm.claim.policyId) {
          $state.go('app.policies.detail', { policyId: vm.claim.policyId });
        }
      };

      vm.addReserve = function () {
        postAction('/reserves', {
          reserveTypeCode: vm.reserveForm.reserveTypeCode,
          reserveAmount: Number(vm.reserveForm.reserveAmount),
          reasonCode: vm.reserveForm.reasonCode,
          effectiveDate: vm.reserveForm.effectiveDate
        }, 'reserve', 'Reserve added.');
      };

      vm.addPayment = function () {
        postAction('/payments', {
          payeeName: vm.paymentForm.payeeName,
          paymentTypeCode: vm.paymentForm.paymentTypeCode,
          paymentAmount: Number(vm.paymentForm.paymentAmount),
          paymentDate: vm.paymentForm.paymentDate,
          checkNumber: vm.paymentForm.checkNumber,
          statusCode: vm.paymentForm.statusCode
        }, 'payment', 'Payment posted.');
      };

      vm.addEvent = function () {
        postAction('/events', {
          eventTypeCode: vm.eventForm.eventTypeCode,
          eventDescription: vm.eventForm.eventDescription,
          eventDate: vm.eventForm.eventDate || null
        }, 'event', 'Timeline event added.');
      };

      vm.addRecovery = function () {
        postAction('/recoveries', {
          recoveryTypeCode: vm.recoveryForm.recoveryTypeCode,
          recoveryAmount: Number(vm.recoveryForm.recoveryAmount),
          recoveryDate: vm.recoveryForm.recoveryDate,
          sourceDescription: vm.recoveryForm.sourceDescription,
          statusCode: vm.recoveryForm.statusCode
        }, 'recovery', 'Recovery recorded.');
      };

      vm.addLitigation = function () {
        postAction('/litigation', {
          caseNumber: vm.litigationForm.caseNumber,
          courtName: vm.litigationForm.courtName,
          attorneyName: vm.litigationForm.attorneyName,
          litigationStatusCode: vm.litigationForm.litigationStatusCode,
          filedDate: vm.litigationForm.filedDate || null,
          trialDate: vm.litigationForm.trialDate || null,
          settlementAmount: vm.litigationForm.settlementAmount != null ? Number(vm.litigationForm.settlementAmount) : null
        }, 'litigation', 'Litigation case added.');
      };

      vm.addFraud = function () {
        postAction('/fraud', {
          reviewStatusCode: vm.fraudForm.reviewStatusCode,
          riskScore: vm.fraudForm.riskScore != null ? Number(vm.fraudForm.riskScore) : null,
          reviewNotes: vm.fraudForm.reviewNotes
        }, 'fraud', 'Fraud review saved.');
      };

      load();

      function postAction(suffix, payload, formKey, successMsg) {
        if (!claimId || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/claims/' + claimId + suffix, payload)
          .then(function () {
            vm.actionSuccess = successMsg;
            vm.showForms[formKey] = false;
            return load();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) || 'Unable to save.';
          })
          .finally(function () {
            vm.isSaving = false;
          });
      }

      function load() {
        vm.isLoading = true;
        vm.error = null;
        claimId = $stateParams.claimId;
        if (!claimId) {
          vm.error = 'Missing claim id.';
          vm.isLoading = false;
          return;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/claims/' + claimId)
          .then(function (data) {
            vm.claim = (data && data.claim) || null;
            vm.reserves = (data && data.reserves) || [];
            vm.payments = (data && data.payments) || [];
            vm.events = (data && data.events) || [];
            vm.recoveries = (data && data.recoveries) || [];
            vm.litigation = (data && data.litigation) || [];
            vm.fraudReviews = (data && data.fraudReviews) || [];
            vm.fraudFlag = !!(data && data.fraudFlag);
            vm.dataSource = vm.claim ? 'database' : 'empty';
            if (!vm.claim) {
              vm.error = 'Claim not found.';
            } else if (!vm.paymentForm.payeeName) {
              vm.paymentForm.payeeName = vm.claim.customerName || '';
            }
          })
          .catch(function (err) {
            vm.claim = null;
            vm.reserves = [];
            vm.payments = [];
            vm.events = [];
            vm.recoveries = [];
            vm.litigation = [];
            vm.fraudReviews = [];
            vm.fraudFlag = false;
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load claim.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
      }

      function today() {
        var d = new Date();
        var mm = String(d.getMonth() + 1);
        if (mm.length < 2) { mm = '0' + mm; }
        var dd = String(d.getDate());
        if (dd.length < 2) { dd = '0' + dd; }
        return d.getFullYear() + '-' + mm + '-' + dd;
      }
    }
  ]);
