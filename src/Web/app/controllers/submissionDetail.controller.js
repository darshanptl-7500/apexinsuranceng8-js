'use strict';

/**
 * Submission detail workbench — LocalDB-backed via api/browse/underwriting/submissions/:id
 */
angular.module('apexApp')
  .controller('SubmissionDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var submissionId = null;

      vm.submission = null;
      vm.riskScore = null;
      vm.questionnaire = [];
      vm.notes = [];
      vm.assessments = [];
      vm.referrals = [];
      vm.quotes = [];
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showForms = {
        questionnaire: false,
        note: false,
        assessment: false,
        referral: false
      };

      vm.questionnaireForm = { riskDescription: '', locationAddress: '', stateCode: '', exposureAmount: null };
      vm.noteForm = { riskDescription: '' };
      vm.assessmentForm = {
        assessmentTypeCode: 'Manual',
        score: null,
        ratingCode: '',
        assessmentNotes: ''
      };
      vm.referralForm = {
        referralReasonCode: 'Authority',
        priorityCode: 'Medium',
        referralNotes: ''
      };

      vm.assessmentTypes = ['Manual', 'Automated', 'Inspection', 'LossControl'];
      vm.ratingCodes = ['A', 'B', 'C', 'D', 'Decline'];
      vm.referralReasons = ['Authority', 'Hazard', 'Appetite', 'Pricing', 'Other'];
      vm.priorities = ['Low', 'Medium', 'High'];

      vm.back = function () {
        $state.go('app.underwriting.queue');
      };

      vm.refresh = load;

      vm.toggleForm = function (name) {
        vm.showForms[name] = !vm.showForms[name];
        vm.actionError = null;
        vm.actionSuccess = null;
      };

      vm.openRating = function () {
        if (submissionId) {
          $state.go('app.underwriting.rating', { submissionId: submissionId });
        }
      };

      vm.openReferral = function (referralId) {
        if (referralId) {
          $state.go('app.underwriting.referralApproval', {
            referralId: referralId,
            submissionId: submissionId
          });
        }
      };

      vm.addQuestionnaire = function () {
        postRisk({
          riskTypeCode: 'Questionnaire',
          riskDescription: vm.questionnaireForm.riskDescription,
          locationAddress: vm.questionnaireForm.locationAddress,
          stateCode: vm.questionnaireForm.stateCode,
          exposureAmount: vm.questionnaireForm.exposureAmount != null
            ? Number(vm.questionnaireForm.exposureAmount)
            : null
        }, 'questionnaire', 'Questionnaire answer added.', function () {
          vm.questionnaireForm = { riskDescription: '', locationAddress: '', stateCode: '', exposureAmount: null };
        });
      };

      vm.addNote = function () {
        postRisk({
          riskTypeCode: 'Note',
          riskDescription: vm.noteForm.riskDescription
        }, 'note', 'UW note added.', function () {
          vm.noteForm = { riskDescription: '' };
        });
      };

      vm.addAssessment = function () {
        postAction('/assessments', {
          assessmentTypeCode: vm.assessmentForm.assessmentTypeCode,
          score: vm.assessmentForm.score != null ? Number(vm.assessmentForm.score) : null,
          ratingCode: vm.assessmentForm.ratingCode,
          assessmentNotes: vm.assessmentForm.assessmentNotes
        }, 'assessment', 'Assessment saved.', function () {
          vm.assessmentForm = {
            assessmentTypeCode: 'Manual',
            score: null,
            ratingCode: '',
            assessmentNotes: ''
          };
        });
      };

      vm.createReferral = function () {
        postAction('/referrals', {
          referralReasonCode: vm.referralForm.referralReasonCode,
          priorityCode: vm.referralForm.priorityCode,
          referralNotes: vm.referralForm.referralNotes
        }, 'referral', 'Referral created.', function () {
          vm.referralForm = {
            referralReasonCode: 'Authority',
            priorityCode: 'Medium',
            referralNotes: ''
          };
        });
      };

      load();

      function postRisk(payload, formKey, successMsg, resetFn) {
        postAction('/risks', payload, formKey, successMsg, resetFn);
      }

      function postAction(suffix, payload, formKey, successMsg, resetFn) {
        if (!submissionId || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/underwriting/submissions/' + submissionId + suffix, payload)
          .then(function () {
            vm.actionSuccess = successMsg;
            vm.showForms[formKey] = false;
            if (resetFn) { resetFn(); }
            return load();
          })
          .catch(function (err) {
            vm.actionError = extractError(err) || 'Unable to save.';
          })
          .finally(function () {
            vm.isSaving = false;
          });
      }

      function load() {
        vm.isLoading = true;
        vm.error = null;
        submissionId = $stateParams.submissionId;
        if (!submissionId) {
          vm.error = 'Missing submission id.';
          vm.isLoading = false;
          return;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/underwriting/submissions/' + submissionId)
          .then(function (data) {
            vm.submission = (data && data.submission) || null;
            vm.riskScore = (data && data.riskScore != null) ? data.riskScore : null;
            vm.questionnaire = (data && data.questionnaire) || [];
            vm.notes = filterNotes((data && data.notes) || (data && data.risks) || []);
            vm.assessments = (data && data.assessments) || [];
            vm.referrals = (data && data.referrals) || [];
            vm.quotes = (data && data.quotes) || [];
            vm.dataSource = vm.submission ? 'database' : 'empty';
            if (!vm.submission) {
              vm.error = 'Submission not found.';
            }
          })
          .catch(function (err) {
            vm.submission = null;
            vm.riskScore = null;
            vm.questionnaire = [];
            vm.notes = [];
            vm.assessments = [];
            vm.referrals = [];
            vm.quotes = [];
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load submission.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
      }

      function filterNotes(items) {
        return (items || []).filter(function (item) {
          return String(item.riskType || '').toLowerCase() === 'note';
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
