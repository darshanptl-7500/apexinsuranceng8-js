'use strict';

/**
 * Scheduled Reports — LocalDB via api/browse/reports/scheduled
 */
angular.module('apexApp')
  .controller('ScheduledReportsController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.catalog = [];
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.frequencyFilter = 'ALL';
      vm.activeFilter = 'ALL';
      vm.frequencyOptions = ['Daily', 'Weekly', 'Monthly'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.busyId = null;
      vm.showForm = false;
      vm.saving = false;
      vm.form = emptyForm();

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.toggleForm = toggleForm;
      vm.save = save;
      vm.run = run;
      vm.toggleActive = toggleActive;
      vm.remove = remove;
      vm.onReportPicked = onReportPicked;
      vm.goCatalog = function () { $state.go('app.reports.catalog'); };
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;

      refresh();

      function emptyForm() {
        return {
          name: '',
          reportId: 'rpt-premium-summary',
          reportName: 'Premium Summary',
          frequency: 'Weekly',
          recipients: '',
          isActive: true
        };
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.frequencyFilter && vm.frequencyFilter !== 'ALL') { params.frequency = vm.frequencyFilter; }
        if (vm.activeFilter && vm.activeFilter !== 'ALL') { params.active = vm.activeFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/reports/scheduled', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.catalog = (data && data.catalog) || [];
            vm.dataSource = vm.items.length || (vm.stats.totalSchedules > 0) ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.catalog = [];
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load schedules — ' + err.message)
              : 'Unable to load schedules.';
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

      function toggleForm() {
        vm.showForm = !vm.showForm;
        if (vm.showForm) {
          vm.form = emptyForm();
          if (vm.catalog.length) {
            vm.form.reportId = vm.catalog[0].id;
            vm.form.reportName = vm.catalog[0].name;
          }
        }
      }

      function onReportPicked() {
        var match = vm.catalog.filter(function (c) { return c.id === vm.form.reportId; })[0];
        if (match) {
          vm.form.reportName = match.name;
        }
      }

      function save() {
        if (vm.saving) { return; }
        var name = (vm.form.name || '').trim();
        if (!name || !vm.form.reportId) {
          vm.error = 'Schedule name and report are required.';
          return;
        }
        vm.saving = true;
        vm.error = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/reports/scheduled', {
          name: name,
          reportId: vm.form.reportId,
          reportName: vm.form.reportName || vm.form.reportId,
          frequency: vm.form.frequency || 'Weekly',
          recipients: (vm.form.recipients || '').trim() || null,
          isActive: !!vm.form.isActive
        })
          .then(function () {
            vm.showForm = false;
            refresh();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create schedule.';
          })
          .finally(function () { vm.saving = false; });
      }

      function run(row) {
        if (!row || !row.reportId) { return; }
        $state.go('app.reports.viewer', { reportId: row.reportId });
      }

      function toggleActive(row) {
        if (!row || !row.id || vm.busyId) { return; }
        vm.busyId = row.id;
        ApiService.put(ACIP_API.BASE_URL + '/browse/reports/scheduled/' + row.id, {
          name: row.name,
          reportId: row.reportId,
          reportName: row.reportName,
          frequency: row.frequency,
          recipients: row.recipients,
          isActive: !row.isActive,
          nextRunDate: row.nextRunDate || null
        })
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to update schedule.';
          })
          .finally(function () { vm.busyId = null; });
      }

      function remove(row) {
        if (!row || !row.id || vm.busyId) { return; }
        if (!window.confirm('Delete schedule “' + row.name + '”?')) { return; }
        vm.busyId = row.id;
        ApiService.delete(ACIP_API.BASE_URL + '/browse/reports/scheduled/' + row.id)
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to delete schedule.';
          })
          .finally(function () { vm.busyId = null; });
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
