'use strict';

/**
 * Compliance reports catalog — fixed set run via GET api/browse/reports/{id}
 */
angular.module('apexApp')
  .controller('ComplianceReportsController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.dataSource = 'unknown';

      vm.refresh = refresh;
      vm.open = open;
      vm.goAuditLog = function () { $state.go('app.audit.log'); };
      vm.goLoginHistory = function () { $state.go('app.audit.loginHistory'); };

      refresh();

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        return ApiService.get(ACIP_API.BASE_URL + '/browse/compliance/reports')
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.stats = (data && data.stats) || {};
            vm.dataSource = vm.items.length ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load compliance reports — ' + err.message)
              : 'Unable to load compliance reports.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function open(row) {
        if (!row || !row.id) { return; }
        $state.go('app.reports.viewer', { reportId: row.id });
      }
    }
  ]);
