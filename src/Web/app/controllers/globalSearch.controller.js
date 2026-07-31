'use strict';

/**
 * Global federated search — LocalDB via api/browse/search
 */
angular.module('apexApp')
  .controller('GlobalSearchController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.isLoading = false;
      vm.error = null;
      vm.message = null;
      vm.success = null;
      vm.searchText = ($stateParams.q || '').trim();
      vm.typeFilter = ($stateParams.type || 'ALL').trim() || 'ALL';
      vm.typeOptions = ['Customer', 'Policy', 'Claim', 'Submission', 'Document'];
      vm.dataSource = 'unknown';
      vm.searched = false;
      vm.saving = false;
      vm.saveName = '';

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.selectType = selectType;
      vm.open = open;
      vm.clear = clear;
      vm.saveCurrent = saveCurrent;
      vm.goSaved = function () { $state.go('app.search.saved'); };

      if (vm.searchText.length >= 2) {
        refresh();
      } else if (vm.searchText.length > 0) {
        vm.message = 'Enter at least 2 characters to search.';
      }

      function refresh() {
        var q = (vm.searchText || '').trim();
        vm.searchText = q;
        vm.error = null;
        vm.message = null;
        vm.success = null;

        if (q.length < 2) {
          vm.items = [];
          vm.stats = {};
          vm.searched = false;
          vm.dataSource = 'empty';
          vm.message = 'Enter at least 2 characters to search.';
          return;
        }

        vm.isLoading = true;
        vm.searched = true;
        $state.go('app.search.global', { q: q, type: vm.typeFilter === 'ALL' ? null : vm.typeFilter }, { notify: false, location: 'replace' });

        var params = { q: q, limit: 50 };
        if (vm.typeFilter && vm.typeFilter !== 'ALL') { params.type = vm.typeFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/search', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.stats = (data && data.stats) || {};
            vm.message = (data && data.message) || null;
            vm.dataSource = vm.items.length ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to search — ' + err.message)
              : 'Unable to search.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        refresh();
      }

      function selectType(type) {
        vm.typeFilter = type || 'ALL';
        if (vm.searchText.length >= 2) {
          refresh();
        }
      }

      function open(row) {
        if (!row || !row.deepLinkState) { return; }
        $state.go(row.deepLinkState, row.deepLinkParams || {});
      }

      function clear() {
        vm.searchText = '';
        vm.typeFilter = 'ALL';
        vm.items = [];
        vm.stats = {};
        vm.message = null;
        vm.error = null;
        vm.success = null;
        vm.searched = false;
        vm.dataSource = 'unknown';
        $state.go('app.search.global', { q: null, type: null }, { notify: false, location: 'replace' });
      }

      function saveCurrent() {
        var q = (vm.searchText || '').trim();
        if (q.length < 2 || vm.saving) { return; }
        var name = (vm.saveName || '').trim();
        if (!name) {
          name = (vm.typeFilter !== 'ALL' ? vm.typeFilter + ': ' : '') + q;
        }
        vm.saving = true;
        vm.error = null;
        vm.success = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/saved-searches', {
          name: name,
          query: q,
          entityType: vm.typeFilter || 'ALL',
          isDefault: false
        })
          .then(function () {
            vm.success = 'Saved “' + name + '”.';
            vm.saveName = '';
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to save search.';
          })
          .finally(function () { vm.saving = false; });
      }
    }
  ]);
