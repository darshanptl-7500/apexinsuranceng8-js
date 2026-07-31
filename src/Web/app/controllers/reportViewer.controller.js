'use strict';

/**
 * Report viewer — runs a catalog report via GET api/browse/reports/{reportId}
 */
angular.module('apexApp')
  .controller('ReportViewerController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;

      vm.reportId = ($stateParams.reportId || '').trim();
      vm.reportTitle = vm.reportId || 'Report';
      vm.reportRows = [];
      vm.columns = [];
      vm.isLoading = true;
      vm.error = null;
      vm.dataSource = 'unknown';
      vm.generatedAtUtc = null;

      vm.refresh = refresh;
      vm.goCatalog = function () { $state.go('app.reports.catalog'); };

      if (!vm.reportId || vm.reportId === 'scheduled') {
        vm.isLoading = false;
        vm.error = 'No report selected.';
        vm.dataSource = 'empty';
      } else {
        refresh();
      }

      function refresh() {
        if (!vm.reportId) { return; }
        vm.isLoading = true;
        vm.error = null;
        return ApiService.get(ACIP_API.BASE_URL + '/browse/reports/' + encodeURIComponent(vm.reportId))
          .then(function (data) {
            vm.reportTitle = (data && data.title) || vm.reportId;
            vm.reportRows = (data && data.rows) || [];
            vm.generatedAtUtc = (data && data.generatedAtUtc) || null;
            vm.columns = vm.reportRows.length ? Object.keys(vm.reportRows[0]) : [];
            vm.dataSource = 'database';
          })
          .catch(function (err) {
            vm.reportRows = [];
            vm.columns = [];
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to run report — ' + err.message)
              : 'Unable to run report.';
          })
          .finally(function () { vm.isLoading = false; });
      }
    }
  ]);
