'use strict';

/**
 * Document upload (metadata) — LocalDB via POST api/browse/documents
 */
angular.module('apexApp')
  .controller('DocumentUploadController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.form = {
        title: '',
        documentTypeCode: 'Other',
        fileName: '',
        mimeType: '',
        fileSizeBytes: null,
        statusCode: 'Pending',
        entityType: '',
        entityId: null,
        queueOcr: false
      };

      vm.categories = [];
      vm.statuses = ['Pending', 'Active', 'Indexed'];
      vm.entityTypes = ['', 'Policy', 'Claim', 'Customer', 'Submission', 'Invoice'];
      vm.isSaving = false;
      vm.error = null;
      vm.success = null;

      vm.back = function () {
        $state.go('app.documents.library');
      };

      vm.handleFile = function (input) {
        var file = input && input.files && input.files[0];
        if (!file) { return; }
        vm.form.fileName = file.name || '';
        vm.form.mimeType = file.type || '';
        vm.form.fileSizeBytes = typeof file.size === 'number' ? file.size : null;
        if (!vm.form.title) {
          vm.form.title = (file.name || '').replace(/\.[^.]+$/, '') || file.name;
        }
      };

      vm.submit = function () {
        if (vm.isSaving) { return; }
        vm.error = null;
        vm.success = null;

        if (!vm.form.title || !String(vm.form.title).trim()) {
          vm.error = 'Title is required.';
          return;
        }
        if (!vm.form.fileName || !String(vm.form.fileName).trim()) {
          vm.error = 'File name is required (type it or choose a file).';
          return;
        }
        if (vm.form.entityType && !(vm.form.entityId > 0)) {
          vm.error = 'Entity id is required when linking to an entity.';
          return;
        }

        vm.isSaving = true;
        var body = {
          title: String(vm.form.title).trim(),
          documentTypeCode: vm.form.documentTypeCode || 'Other',
          fileName: String(vm.form.fileName).trim(),
          mimeType: vm.form.mimeType || null,
          fileSizeBytes: vm.form.fileSizeBytes != null ? Number(vm.form.fileSizeBytes) : 0,
          statusCode: vm.form.statusCode || 'Pending',
          entityType: vm.form.entityType || null,
          entityId: vm.form.entityType ? Number(vm.form.entityId) : null,
          queueOcr: !!vm.form.queueOcr
        };

        ApiService.post(ACIP_API.BASE_URL + '/browse/documents/create', body)
          .then(function (data) {
            var id = data && data.id;
            vm.success = 'Document registered #' + id + '.';
            if (id) {
              $state.go('app.documents.viewer', { documentId: id });
            }
          })
          .catch(function (err) {
            vm.error = (err && err.message) ? err.message : 'Upload failed.';
          })
          .finally(function () { vm.isSaving = false; });
      };

      ApiService.get(ACIP_API.BASE_URL + '/browse/documents/categories')
        .then(function (data) {
          var items = (data && data.items) || [];
          vm.categories = items.map(function (c) { return c.code; });
          if (vm.categories.indexOf('Other') < 0) {
            vm.categories.push('Other');
          }
          if (!vm.form.documentTypeCode && vm.categories.length) {
            vm.form.documentTypeCode = vm.categories[0];
          }
        })
        .catch(function () {
          vm.categories = ['Policy', 'Claim', 'Underwriting', 'Billing', 'Correspondence', 'Other'];
        });
    }
  ]);
