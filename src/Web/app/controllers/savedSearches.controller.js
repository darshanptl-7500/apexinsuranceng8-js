'use strict';

/**
 * Saved searches — LocalDB via api/browse/saved-searches
 */
angular.module('apexApp')
  .controller('SavedSearchesController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.typeFilter = 'ALL';
      vm.typeOptions = ['ALL', 'Customer', 'Policy', 'Claim', 'Submission', 'Document'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.busyId = null;
      vm.showForm = false;
      vm.form = { name: '', query: '', entityType: 'ALL', isDefault: false };
      vm.saving = false;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.run = run;
      vm.remove = remove;
      vm.toggleForm = toggleForm;
      vm.save = save;
      vm.goGlobal = function () { $state.go('app.search.global'); };
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.typeFilter && vm.typeFilter !== 'ALL') { params.type = vm.typeFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/saved-searches', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.dataSource = vm.items.length || (vm.stats.totalSaved > 0) ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load saved searches — ' + err.message)
              : 'Unable to load saved searches.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.page = 1;
        refresh();
      }

      function setPageSize(size) {
        size = parseInt(size, 10);
        if ([50, 100, 200].indexOf(size) < 0) {
          size = 50;
        }
        vm.pageSize = size;
        vm.page = 1;
        return refresh();
      }

      function run(row) {
        if (!row) { return; }
        var q = row.query || '';
        var type = row.type || row.entityType || 'ALL';
        $state.go('app.search.global', {
          q: q,
          type: type === 'ALL' ? null : type
        });
      }

      function remove(row) {
        if (!row || !row.id || vm.busyId) { return; }
        if (!window.confirm('Delete saved search “' + row.name + '”?')) { return; }
        vm.busyId = row.id;
        ApiService.delete(ACIP_API.BASE_URL + '/browse/saved-searches/' + row.id)
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to delete saved search.';
          })
          .finally(function () { vm.busyId = null; });
      }

      function toggleForm() {
        vm.showForm = !vm.showForm;
        if (vm.showForm) {
          vm.form = { name: '', query: '', entityType: 'ALL', isDefault: false };
        }
      }

      function save() {
        if (vm.saving) { return; }
        var name = (vm.form.name || '').trim();
        var query = (vm.form.query || '').trim();
        if (!name || query.length < 2) {
          vm.error = 'Name and a query of at least 2 characters are required.';
          return;
        }
        vm.saving = true;
        vm.error = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/saved-searches', {
          name: name,
          query: query,
          entityType: vm.form.entityType || 'ALL',
          isDefault: !!vm.form.isDefault
        })
          .then(function () {
            vm.showForm = false;
            refresh();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to save search.';
          })
          .finally(function () { vm.saving = false; });
      }

      function nextPage() {
        if (vm.page * vm.pageSize >= vm.total) { return; }
        vm.page += 1;
        refresh();
      }

      function prevPage() {
        if (vm.page <= 1) { return; }
        vm.page -= 1;
        refresh();
      }
    }
  ]);
