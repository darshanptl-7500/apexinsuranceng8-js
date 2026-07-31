'use strict';

/**
 * Customer detail workbench — LocalDB-backed via api/customerViews/:id
 */
angular.module('apexApp')
  .controller('CustomerDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var customerId = null;

      vm.customer = null;
      vm.addresses = [];
      vm.contacts = [];
      vm.policies = [];
      vm.notes = [];
      vm.isLoading = true;
      vm.isSaving = false;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.dataSource = 'unknown';
      vm.showEdit = false;
      vm.showNote = false;

      vm.editForm = {};
      vm.noteForm = { noteTypeCode: 'General', noteText: '', isPinned: false };

      vm.customerTypes = ['Commercial', 'Individual', 'Government', 'NonProfit'];
      vm.statuses = ['Active', 'Prospect', 'Suspended'];
      vm.noteTypes = ['General', 'Service', 'Underwriting', 'Billing', 'Compliance'];

      vm.back = function () {
        $state.go('app.customers.list');
      };

      vm.refresh = load;

      vm.openBroker = function () {
        if (vm.customer && vm.customer.primaryBrokerId) {
          $state.go('app.brokers.detail', { brokerId: vm.customer.primaryBrokerId });
        }
      };

      vm.openPolicy = function (policyId) {
        if (policyId) {
          $state.go('app.policies.detail', { policyId: policyId });
        }
      };

      vm.toggleEdit = function () {
        vm.showEdit = !vm.showEdit;
        vm.showNote = false;
        vm.actionError = null;
        vm.actionSuccess = null;
        if (vm.showEdit && vm.customer) {
          vm.editForm = {
            legalName: vm.customer.legalName,
            dbaName: vm.customer.dbaName || '',
            customerTypeCode: vm.customer.customerType,
            statusCode: vm.customer.status,
            industryCode: vm.customer.industryCode || '',
            naicsCode: vm.customer.naicsCode || '',
            sicCode: vm.customer.sicCode || '',
            taxId: vm.customer.taxId || '',
            annualRevenue: vm.customer.annualRevenue,
            employeeCount: vm.customer.employeeCount,
            yearsInBusiness: vm.customer.yearsInBusiness,
            creditRating: vm.customer.creditRating || '',
            primaryBrokerId: vm.customer.primaryBrokerId
          };
        }
      };

      vm.toggleNote = function () {
        vm.showNote = !vm.showNote;
        vm.showEdit = false;
        vm.actionError = null;
        vm.actionSuccess = null;
      };

      vm.save = function () {
        if (!customerId || vm.isSaving) { return; }
        if (!vm.editForm.legalName) {
          vm.actionError = 'Legal name is required.';
          return;
        }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.put(ACIP_API.BASE_URL + '/customerViews/' + customerId, {
          legalName: vm.editForm.legalName,
          dbaName: vm.editForm.dbaName,
          customerTypeCode: vm.editForm.customerTypeCode,
          statusCode: vm.editForm.statusCode,
          industryCode: vm.editForm.industryCode,
          naicsCode: vm.editForm.naicsCode,
          sicCode: vm.editForm.sicCode,
          taxId: vm.editForm.taxId,
          annualRevenue: vm.editForm.annualRevenue != null ? Number(vm.editForm.annualRevenue) : null,
          employeeCount: vm.editForm.employeeCount != null ? Number(vm.editForm.employeeCount) : null,
          yearsInBusiness: vm.editForm.yearsInBusiness != null ? Number(vm.editForm.yearsInBusiness) : null,
          creditRating: vm.editForm.creditRating,
          primaryBrokerId: vm.editForm.primaryBrokerId != null ? Number(vm.editForm.primaryBrokerId) : null
        })
          .then(function () {
            vm.showEdit = false;
            vm.actionSuccess = 'Customer updated.';
            return load();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) ? err.message : 'Update failed.';
          })
          .finally(function () { vm.isSaving = false; });
      };

      vm.addNote = function () {
        if (!customerId || vm.isSaving) { return; }
        if (!vm.noteForm.noteText) {
          vm.actionError = 'Note text is required.';
          return;
        }
        vm.isSaving = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.post(ACIP_API.BASE_URL + '/customerViews/' + customerId + '/notes', {
          noteTypeCode: vm.noteForm.noteTypeCode,
          noteText: vm.noteForm.noteText,
          isPinned: !!vm.noteForm.isPinned
        })
          .then(function () {
            vm.showNote = false;
            vm.noteForm = { noteTypeCode: 'General', noteText: '', isPinned: false };
            vm.actionSuccess = 'Note added.';
            return load();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) ? err.message : 'Could not add note.';
          })
          .finally(function () { vm.isSaving = false; });
      };

      function load() {
        customerId = parseInt($stateParams.customerId, 10);
        if (!customerId) {
          vm.error = 'Invalid customer id.';
          vm.isLoading = false;
          return;
        }
        vm.isLoading = true;
        vm.error = null;
        return ApiService.get(ACIP_API.BASE_URL + '/customerViews/' + customerId)
          .then(function (data) {
            vm.customer = data && data.customer;
            vm.addresses = (data && data.addresses) || [];
            vm.contacts = (data && data.contacts) || [];
            vm.policies = (data && data.policies) || [];
            vm.notes = (data && data.notes) || [];
            vm.dataSource = vm.customer ? 'database' : 'empty';
            if (!vm.customer) {
              vm.error = 'Customer not found.';
            }
          })
          .catch(function (err) {
            vm.customer = null;
            vm.dataSource = 'demo';
            vm.error = (err && err.message) ? err.message : 'Unable to load customer.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      load();
    }
  ]);
