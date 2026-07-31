'use strict';

/**
 * CustomersListController - customer browse workbench
 */
angular.module('apexApp')
  .controller('CustomersListController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.filteredCount = 0;
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.statusFilter = 'ALL';
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.open = open;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;

      init();

      function init() {
        refresh();
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;

        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) {
          params.q = vm.searchText;
        }
        if (vm.statusFilter && vm.statusFilter !== 'ALL') {
          params.status = vm.statusFilter;
        }

        return ApiService.get(ACIP_API.BASE_URL + '/customerViews', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.filteredCount = vm.items.length;
            vm.dataSource = vm.items.length ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.dataSource = 'demo';
            vm.error = (err && err.message)
              ? ('API unavailable — ' + err.message)
              : 'Unable to load customers.';
          })
          .finally(function () {
            vm.isLoading = false;
          });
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

      function open(row) {
        var id = row && (row.id || row.Id);
        if (!id) { return; }
        $state.go('app.workbench.record', { type: 'customer', id: id, tab: 'overview' });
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
