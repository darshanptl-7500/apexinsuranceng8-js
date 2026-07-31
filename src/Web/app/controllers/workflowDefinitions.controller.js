'use strict';

/**
 * Workflow definitions — read-only list (P2 #18; full designer deferred)
 */
angular.module('apexApp')
  .controller('WorkflowDefinitionsController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.entityTypes = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.entityFilter = 'ALL';
      vm.statusFilter = 'ALL';
      vm.statusOptions = ['Active', 'Inactive'];
      vm.dataSource = 'unknown';
      vm.selected = null;
      vm.readOnly = true;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.select = select;
      vm.goTasks = function () { $state.go('app.workflow.tasks'); };
      vm.goSla = function () { $state.go('app.workflow.sla'); };
      vm.goCreate = function () { $state.go('app.workflow.create'); };

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {};
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.entityFilter && vm.entityFilter !== 'ALL') { params.entityType = vm.entityFilter; }
        if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/workflow/definitions', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.entityTypes = (data && data.entityTypes) || [];
            vm.stats = (data && data.stats) || {};
            vm.readOnly = !(data && data.readOnly === false);
            vm.dataSource = vm.items.length || (vm.stats.definitionCount > 0) ? 'database' : 'empty';
            if (vm.selected) {
              var still = vm.items.filter(function (r) { return r.id === vm.selected.id; })[0];
              vm.selected = still || null;
            }
          })
          .catch(function (err) {
            vm.items = [];
            vm.entityTypes = [];
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load workflow definitions — ' + err.message)
              : 'Unable to load workflow definitions.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.selected = null;
        refresh();
      }

      function select(row) {
        vm.selected = row;
      }
    }
  ]);
