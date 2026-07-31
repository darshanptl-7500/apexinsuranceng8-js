'use strict';

/**
 * Admin role–permission matrix — LocalDB via api/browse/admin/permissions (read-only)
 */
angular.module('apexApp')
  .controller('AdminPermissionsMatrixController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.roles = [];
      vm.permissions = [];
      vm.modules = [];
      vm.moduleGroups = [];
      vm.stats = {};
      vm.grantMap = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.moduleFilter = 'ALL';
      vm.dataSource = 'unknown';
      vm.readOnly = true;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.hasGrant = hasGrant;
      vm.goUsers = function () { $state.go('app.admin.users'); };
      vm.goRoles = function () { $state.go('app.admin.roles'); };
      vm.goFlags = function () { $state.go('app.admin.featureFlags'); };
      vm.goSystem = function () { $state.go('app.admin.system'); };

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {};
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.moduleFilter && vm.moduleFilter !== 'ALL') { params.module = vm.moduleFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/admin/permissions', { params: params })
          .then(function (data) {
            vm.roles = (data && data.roles) || [];
            vm.permissions = (data && data.permissions) || [];
            vm.modules = (data && data.modules) || [];
            vm.stats = (data && data.stats) || {};
            vm.readOnly = !(data && data.readOnly === false);
            vm.grantMap = {};
            ((data && data.grants) || []).forEach(function (g) {
              if (g && g.roleCode && g.permissionCode) {
                vm.grantMap[g.roleCode + '|' + g.permissionCode] = true;
              }
            });
            vm.moduleGroups = buildGroups(vm.permissions);
            vm.dataSource = vm.permissions.length ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.roles = [];
            vm.permissions = [];
            vm.modules = [];
            vm.moduleGroups = [];
            vm.stats = {};
            vm.grantMap = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load permissions — ' + err.message)
              : 'Unable to load permissions.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        refresh();
      }

      function hasGrant(roleCode, permissionCode) {
        return !!vm.grantMap[roleCode + '|' + permissionCode];
      }

      function buildGroups(perms) {
        var order = [];
        var map = {};
        (perms || []).forEach(function (p) {
          var key = p.moduleCode || 'Other';
          if (!map[key]) {
            map[key] = { moduleCode: key, permissions: [] };
            order.push(map[key]);
          }
          map[key].permissions.push(p);
        });
        return order;
      }
    }
  ]);
