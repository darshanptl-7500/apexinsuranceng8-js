'use strict';

/**
 * System configuration — LocalDB app.SystemSettings (safe edit of non-encrypted values)
 */
angular.module('apexApp')
  .controller('SystemConfigController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.categories = [];
      vm.categoryGroups = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.success = null;
      vm.searchText = '';
      vm.categoryFilter = 'ALL';
      vm.dataSource = 'unknown';
      vm.editId = null;
      vm.editValue = '';
      vm.saving = false;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.startEdit = startEdit;
      vm.cancelEdit = cancelEdit;
      vm.save = save;
      vm.goUsers = function () { $state.go('app.admin.users'); };
      vm.goRoles = function () { $state.go('app.admin.roles'); };
      vm.goPermissions = function () { $state.go('app.admin.permissions'); };
      vm.goFlags = function () { $state.go('app.admin.featureFlags'); };

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {};
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.categoryFilter && vm.categoryFilter !== 'ALL') { params.category = vm.categoryFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/admin/systemSettings', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.categories = (data && data.categories) || [];
            vm.stats = (data && data.stats) || {};
            vm.categoryGroups = buildGroups(vm.items);
            vm.dataSource = vm.items.length || (vm.stats.totalSettings > 0) ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.categories = [];
            vm.categoryGroups = [];
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load system settings — ' + err.message)
              : 'Unable to load system settings.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.editId = null;
        refresh();
      }

      function startEdit(row) {
        if (!row || !row.canEdit) { return; }
        vm.editId = row.id;
        vm.editValue = row.value;
        vm.success = null;
        vm.error = null;
      }

      function cancelEdit() {
        vm.editId = null;
        vm.editValue = '';
      }

      function save(row) {
        if (!row || !row.canEdit || vm.saving) { return; }
        vm.saving = true;
        vm.error = null;
        vm.success = null;
        ApiService.put(ACIP_API.BASE_URL + '/browse/admin/systemSettings/' + row.id, { value: vm.editValue })
          .then(function (data) {
            row.value = (data && data.value != null) ? data.value : vm.editValue;
            row.modifiedDate = (data && data.modifiedDate) || new Date();
            vm.success = 'Updated ' + row.key + '.';
            vm.editId = null;
            vm.editValue = '';
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to update setting.';
          })
          .finally(function () { vm.saving = false; });
      }

      function buildGroups(items) {
        var order = [];
        var map = {};
        (items || []).forEach(function (row) {
          var key = row.category || 'General';
          if (!map[key]) {
            map[key] = { category: key, settings: [] };
            order.push(map[key]);
          }
          map[key].settings.push(row);
        });
        return order;
      }
    }
  ]);
