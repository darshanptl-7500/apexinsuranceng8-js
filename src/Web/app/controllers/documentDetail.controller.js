'use strict';

/**
 * Document detail workbench — versions, OCR, approval, sharing via api/browse/documents/:id
 */
angular.module('apexApp')
  .controller('DocumentDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var documentId = null;

      vm.document = null;
      vm.versions = [];
      vm.ocrJobs = [];
      vm.metadata = [];
      vm.approvals = [];
      vm.shares = [];
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showForms = {
        version: false,
        ocr: false,
        approval: false,
        share: false
      };

      vm.versionForm = { changeDescription: '', fileName: '' };
      vm.ocrForm = { statusCode: 'Pending', extractedText: '' };
      vm.approvalForm = { statusCode: 'Approved', decisionNotes: '' };
      vm.shareForm = { sharedWithEmail: '', accessLevelCode: 'Read', expiresOn: '' };

      vm.approvalStatuses = ['Approved', 'Rejected', 'Pending'];
      vm.accessLevels = ['Read', 'Download', 'Edit'];

      vm.back = function () {
        $state.go('app.documents.library');
      };

      vm.refresh = load;

      vm.toggleForm = function (name) {
        vm.showForms[name] = !vm.showForms[name];
        vm.actionError = null;
        vm.actionSuccess = null;
      };

      vm.addVersion = function () {
        postAction('/versions', {
          changeDescription: vm.versionForm.changeDescription,
          fileName: vm.versionForm.fileName || null
        }, function () {
          vm.showForms.version = false;
          vm.versionForm = { changeDescription: '', fileName: '' };
          vm.actionSuccess = 'New version recorded.';
        });
      };

      vm.queueOcr = function () {
        postAction('/ocr', {
          statusCode: vm.ocrForm.statusCode || 'Pending',
          extractedText: vm.ocrForm.extractedText
        }, function () {
          vm.showForms.ocr = false;
          vm.ocrForm = { statusCode: 'Pending', extractedText: '' };
          vm.actionSuccess = 'OCR job queued for simulator processing.';
        });
      };

      vm.submitApproval = function () {
        postAction('/approvals', {
          statusCode: vm.approvalForm.statusCode,
          decisionNotes: vm.approvalForm.decisionNotes
        }, function () {
          vm.showForms.approval = false;
          vm.approvalForm = { statusCode: 'Approved', decisionNotes: '' };
          vm.actionSuccess = 'Approval decision saved.';
        });
      };

      vm.share = function () {
        if (!vm.shareForm.sharedWithEmail) {
          vm.actionError = 'Email is required to share.';
          return;
        }
        postAction('/shares', {
          sharedWithEmail: vm.shareForm.sharedWithEmail,
          accessLevelCode: vm.shareForm.accessLevelCode,
          expiresOn: vm.shareForm.expiresOn || null
        }, function () {
          vm.showForms.share = false;
          vm.shareForm = { sharedWithEmail: '', accessLevelCode: 'Read', expiresOn: '' };
          vm.actionSuccess = 'Document shared.';
        });
      };

      function postAction(suffix, body, onSuccess) {
        if (!documentId || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/documents/' + documentId + suffix, body)
          .then(function () {
            if (onSuccess) { onSuccess(); }
            return load();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) ? err.message : 'Action failed.';
          })
          .finally(function () { vm.isSaving = false; });
      }

      function load() {
        documentId = parseInt($stateParams.documentId, 10);
        if (!documentId) {
          vm.error = 'Invalid document id.';
          vm.isLoading = false;
          return;
        }
        vm.isLoading = true;
        vm.error = null;
        return ApiService.get(ACIP_API.BASE_URL + '/browse/documents/' + documentId)
          .then(function (data) {
            vm.document = data && data.document;
            vm.versions = (data && data.versions) || [];
            vm.ocrJobs = (data && data.ocrJobs) || [];
            vm.metadata = (data && data.metadata) || [];
            vm.approvals = (data && data.approvals) || [];
            vm.shares = (data && data.shares) || [];
            vm.dataSource = vm.document ? 'database' : 'empty';
            if (!vm.document) {
              vm.error = 'Document not found.';
            }
          })
          .catch(function (err) {
            vm.document = null;
            vm.dataSource = 'demo';
            vm.error = (err && err.message) ? err.message : 'Unable to load document.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      load();
    }
  ]);
