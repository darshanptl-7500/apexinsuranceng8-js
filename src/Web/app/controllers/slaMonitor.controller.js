'use strict';

/**
 * SLA Monitor — open workflow tasks by due-date bucket (api/browse/workflow/sla)
 */
angular.module('apexApp')
  .controller('SlaMonitorController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.buckets = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.bucketFilter = 'ALL';
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.completingId = null;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.selectBucket = selectBucket;
      vm.complete = complete;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;
      vm.goTasks = function () { $state.go('app.workflow.tasks'); };
      vm.goCreate = function () { $state.go('app.workflow.create'); };
      vm.formatSla = formatSla;

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.bucketFilter && vm.bucketFilter !== 'ALL') { params.bucket = vm.bucketFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/workflow/sla', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.buckets = (data && data.buckets) || [];
            vm.dataSource = vm.items.length || (vm.stats.open > 0) ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.buckets = [];
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load SLA monitor — ' + err.message)
              : 'Unable to load SLA monitor.';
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

      function selectBucket(code) {
        vm.bucketFilter = code || 'ALL';
        applyFilters();
      }

      function complete(row) {
        if (!row || !row.id || vm.completingId) { return; }
        vm.completingId = row.id;
        ApiService.post(ACIP_API.BASE_URL + '/dashboard/workQueue/tasks/' + row.id + '/complete', {})
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to complete task.';
          })
          .finally(function () { vm.completingId = null; });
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

      function formatSla(row) {
        if (!row || row.minutesToDue == null) { return 'No due date'; }
        var m = row.minutesToDue;
        if (m < 0) {
          var late = Math.abs(m);
          if (late < 60) { return late + 'm overdue'; }
          if (late < 1440) { return Math.floor(late / 60) + 'h overdue'; }
          return Math.floor(late / 1440) + 'd overdue';
        }
        if (m < 60) { return m + 'm left'; }
        if (m < 1440) { return Math.floor(m / 60) + 'h left'; }
        return Math.floor(m / 1440) + 'd left';
      }
    }
  ]);
