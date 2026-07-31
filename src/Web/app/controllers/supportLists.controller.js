'use strict';

/**
 * Support module lists: workflow, reports, audit, admin
 */
(function () {
  angular.module('apexApp')
    .controller('WorkflowTasksListController', [
      '$state',
      'ApiService',
      'ACIP_API',
      'ACIP_DEFAULT_PAGE_SIZE',
      function ($state, ApiService, ACIP_API, ACIP_DEFAULT_PAGE_SIZE) {
        var vm = this;
        vm.items = [];
        vm.stats = {};
        vm.isLoading = true;
        vm.error = null;
        vm.searchText = '';
        vm.statusFilter = 'ALL';
        vm.statusOptions = ['Pending', 'Assigned', 'InProgress', 'Completed'];
        vm.page = 1;
        vm.pageSize = ACIP_DEFAULT_PAGE_SIZE || 50;
        vm.total = 0;
        vm.selected = null;

        vm.refresh = refresh;
        vm.applyFilters = applyFilters;
        vm.setPageSize = setPageSize;
        vm.open = open;
        vm.closeDetail = closeDetail;
        vm.openRelated = openRelated;
        vm.nextPage = nextPage;
        vm.prevPage = prevPage;
        vm.canOpenRelated = canOpenRelated;

        refresh();

        function refresh() {
          vm.isLoading = true;
          vm.error = null;
          var params = {
            page: vm.page,
            pageSize: vm.pageSize
          };
          if (vm.searchText) { params.q = vm.searchText; }
          if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

          return ApiService.get(ACIP_API.BASE_URL + '/browse/workflow/tasks', { params: params })
            .then(function (data) {
              vm.items = (data && data.items) || [];
              vm.total = (data && data.total) || vm.items.length;
              vm.stats = (data && data.stats) || {};
              if (vm.selected) {
                var still = null;
                vm.items.forEach(function (row) {
                  if (row.id === vm.selected.id) { still = row; }
                });
                vm.selected = still;
              }
            })
            .catch(function (err) {
              vm.items = [];
              vm.total = 0;
              vm.error = (err && err.message) ? ('API unavailable — ' + err.message) : 'Unable to load workflow tasks.';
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
            size = ACIP_DEFAULT_PAGE_SIZE || 50;
          }
          vm.pageSize = size;
          vm.page = 1;
          return refresh();
        }

        function open(row) {
          if (!row) { return; }
          vm.selected = row;
        }

        function closeDetail() {
          vm.selected = null;
        }

        function workbenchType(entityType) {
          var t = String(entityType || '').toLowerCase();
          if (t === 'customer' || t === 'customers') { return 'customer'; }
          if (t === 'policy' || t === 'policies') { return 'policy'; }
          if (t === 'claim' || t === 'claims') { return 'claim'; }
          if (t === 'submission' || t === 'submissions') { return 'submission'; }
          return null;
        }

        function canOpenRelated(row) {
          row = row || vm.selected;
          return !!(row && row.entityId && workbenchType(row.entityType));
        }

        function openRelated(row) {
          row = row || vm.selected;
          if (!canOpenRelated(row)) { return; }
          $state.go('app.workbench.record', {
            type: workbenchType(row.entityType),
            id: row.entityId,
            tab: 'overview'
          });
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
    ])
    .controller('ReportsCatalogListController', [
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
        vm.dataSource = 'unknown';

        vm.refresh = refresh;
        vm.applyFilters = applyFilters;
        vm.open = open;
        vm.goScheduled = function () { $state.go('app.reports.scheduled'); };

        refresh();

        function refresh() {
          vm.isLoading = true;
          vm.error = null;
          var params = {};
          if (vm.searchText) { params.q = vm.searchText; }
          return ApiService.get(ACIP_API.BASE_URL + '/browse/reports', { params: params })
            .then(function (data) {
              vm.items = (data && data.items) || [];
              vm.stats = (data && data.stats) || {};
              vm.dataSource = vm.items.length ? 'database' : 'empty';
            })
            .catch(function (err) {
              vm.items = [];
              vm.dataSource = 'error';
              vm.error = (err && err.message) ? ('API unavailable — ' + err.message) : 'Unable to load reports.';
            })
            .finally(function () { vm.isLoading = false; });
        }

        function applyFilters() { refresh(); }

        function open(row) {
          if (!row || !row.id) { return; }
          $state.go('app.reports.viewer', { reportId: row.id });
        }
      }
    ])
    .controller('AuditLogListController', browseList({
      endpoint: '/browse/audit',
      emptyMessage: 'Unable to load audit log.',
      statusOptions: ['INSERT', 'UPDATE', 'DELETE']
    }))
    .controller('LoginHistoryListController', [
      '$timeout',
      'ApiService',
      'ACIP_API',
      'ACIP_DEFAULT_PAGE_SIZE',
      function ($timeout, ApiService, ACIP_API, ACIP_DEFAULT_PAGE_SIZE) {
        var vm = this;
        var charts = [];

        vm.items = [];
        vm.stats = {};
        vm.charts = { byResult: [], byDay: [], topUsers: [] };
        vm.isLoading = true;
        vm.error = null;
        vm.searchText = '';
        vm.statusFilter = 'ALL';
        vm.statusOptions = ['Success', 'Failed', 'Locked', 'MfaRequired'];
        vm.page = 1;
        vm.pageSize = ACIP_DEFAULT_PAGE_SIZE || 50;
        vm.total = 0;

        vm.refresh = refresh;
        vm.applyFilters = applyFilters;
        vm.setPageSize = setPageSize;
        vm.nextPage = nextPage;
        vm.prevPage = prevPage;

        refresh();

        function refresh() {
          vm.isLoading = true;
          vm.error = null;
          var params = { page: vm.page, pageSize: vm.pageSize };
          if (vm.searchText) { params.q = vm.searchText; }
          if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

          return ApiService.get(ACIP_API.BASE_URL + '/browse/login-history', { params: params })
            .then(function (data) {
              vm.items = (data && data.items) || [];
              vm.total = (data && data.total) || vm.items.length;
              vm.stats = (data && data.stats) || {};
              vm.charts = (data && data.charts) || { byResult: [], byDay: [], topUsers: [] };
              $timeout(renderCharts, 40);
            })
            .catch(function (err) {
              vm.items = [];
              vm.charts = { byResult: [], byDay: [], topUsers: [] };
              destroyCharts();
              vm.error = (err && err.message) ? ('API unavailable — ' + err.message) : 'Unable to load login history.';
            })
            .finally(function () { vm.isLoading = false; });
        }

        function applyFilters() {
          vm.page = 1;
          refresh();
        }

        function setPageSize(size) {
          vm.pageSize = size || vm.pageSize;
          vm.page = 1;
          refresh();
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

        function destroyCharts() {
          charts.forEach(function (c) {
            try { c.destroy(); } catch (e) { /* ignore */ }
          });
          charts = [];
        }

        function renderCharts() {
          if (typeof Chart === 'undefined') { return; }
          destroyCharts();

          var resultEl = document.getElementById('loginChartByResult');
          var dayEl = document.getElementById('loginChartByDay');
          var userEl = document.getElementById('loginChartTopUsers');
          if (!resultEl || !dayEl || !userEl) { return; }

          var byResult = (vm.charts.byResult || []).filter(function (x) { return (x.count || 0) > 0; });
          if (!byResult.length) {
            byResult = [
              { name: 'Success', count: vm.stats.success || 0 },
              { name: 'Failed', count: vm.stats.failed || 0 },
              { name: 'Locked', count: vm.stats.locked || 0 },
              { name: 'MfaRequired', count: vm.stats.mfaRequired || 0 }
            ].filter(function (x) { return x.count > 0; });
          }

          var resultColors = {
            Success: '#1b7a4c',
            Failed: '#c0392b',
            Locked: '#d68910',
            MfaRequired: '#2980b9'
          };

          charts.push(new Chart(resultEl.getContext('2d'), {
            type: 'doughnut',
            data: {
              labels: byResult.map(function (x) { return x.name; }),
              datasets: [{
                data: byResult.map(function (x) { return x.count; }),
                backgroundColor: byResult.map(function (x) { return resultColors[x.name] || '#5c6b7a'; }),
                borderWidth: 0
              }]
            },
            options: {
              responsive: true,
              maintainAspectRatio: false,
              legend: { position: 'right' },
              title: { display: true, text: 'Results mix', fontSize: 13 }
            }
          }));

          var byDay = vm.charts.byDay || [];
          charts.push(new Chart(dayEl.getContext('2d'), {
            type: 'bar',
            data: {
              labels: byDay.map(function (x) { return (x.day || '').slice(5); }),
              datasets: [
                {
                  label: 'Success',
                  data: byDay.map(function (x) { return x.success || 0; }),
                  backgroundColor: '#1b7a4c'
                },
                {
                  label: 'Failed',
                  data: byDay.map(function (x) { return x.failed || 0; }),
                  backgroundColor: '#c0392b'
                },
                {
                  label: 'Other',
                  data: byDay.map(function (x) { return x.other || 0; }),
                  backgroundColor: '#7f8c8d'
                }
              ]
            },
            options: {
              responsive: true,
              maintainAspectRatio: false,
              legend: { position: 'bottom' },
              title: { display: true, text: 'Last 14 days', fontSize: 13 },
              scales: {
                xAxes: [{ stacked: true }],
                yAxes: [{ stacked: true, ticks: { beginAtZero: true, precision: 0 } }]
              }
            }
          }));

          var topUsers = vm.charts.topUsers || [];
          charts.push(new Chart(userEl.getContext('2d'), {
            type: 'horizontalBar',
            data: {
              labels: topUsers.map(function (x) { return x.userName; }),
              datasets: [
                {
                  label: 'Attempts',
                  data: topUsers.map(function (x) { return x.attempts || 0; }),
                  backgroundColor: '#0a7a74'
                },
                {
                  label: 'Failed',
                  data: topUsers.map(function (x) { return x.failed || 0; }),
                  backgroundColor: '#c45c3a'
                }
              ]
            },
            options: {
              responsive: true,
              maintainAspectRatio: false,
              legend: { position: 'bottom' },
              title: { display: true, text: 'Top users by attempts', fontSize: 13 },
              scales: {
                xAxes: [{ ticks: { beginAtZero: true, precision: 0 } }]
              }
            }
          }));
        }
      }
    ])
    .controller('AdminRolesListController', browseList({
      endpoint: '/browse/admin/roles',
      emptyMessage: 'Unable to load roles.',
      noPaging: true
    }))
    .controller('AdminFeatureFlagsListController', browseList({
      endpoint: '/browse/admin/featureFlags',
      emptyMessage: 'Unable to load feature flags.',
      noPaging: true
    }))
    .controller('DocumentsListController', [
      '$state',
      'ApiService',
      'ACIP_API',
      'ACIP_DEFAULT_PAGE_SIZE',
      function ($state, ApiService, ACIP_API, ACIP_DEFAULT_PAGE_SIZE) {
        var vm = this;
        vm.items = [];
        vm.stats = {};
        vm.categories = [];
        vm.isLoading = true;
        vm.error = null;
        vm.searchText = '';
        vm.statusFilter = 'ALL';
        vm.typeFilter = 'ALL';
        vm.statusOptions = ['Active', 'Indexed', 'Archived', 'Pending', 'Approved', 'Rejected'];
        vm.page = 1;
        vm.pageSize = ACIP_DEFAULT_PAGE_SIZE || 50;
        vm.total = 0;
        vm.dataSource = 'unknown';

        vm.refresh = refresh;
        vm.applyFilters = applyFilters;
        vm.setPageSize = setPageSize;
        vm.open = open;
        vm.nextPage = nextPage;
        vm.prevPage = prevPage;
        vm.goOcrQueue = function () { $state.go('app.documents.ocrQueue'); };
        vm.goUpload = function () { $state.go('app.documents.upload'); };

        loadCategories();
        refresh();

        function loadCategories() {
          ApiService.get(ACIP_API.BASE_URL + '/browse/documents/categories')
            .then(function (data) {
              vm.categories = (data && data.items) || [];
            })
            .catch(function () { vm.categories = []; });
        }

        function refresh() {
          vm.isLoading = true;
          vm.error = null;
          var params = {
            page: vm.page,
            pageSize: vm.pageSize
          };
          if (vm.searchText) { params.q = vm.searchText; }
          if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }
          if (vm.typeFilter && vm.typeFilter !== 'ALL') { params.type = vm.typeFilter; }

          return ApiService.get(ACIP_API.BASE_URL + '/browse/documents', { params: params })
            .then(function (data) {
              vm.items = (data && data.items) || [];
              vm.total = (data && data.total) || vm.items.length;
              vm.stats = (data && data.stats) || {};
              vm.dataSource = vm.items.length ? 'database' : 'empty';
            })
            .catch(function (err) {
              vm.items = [];
              vm.total = 0;
              vm.dataSource = 'demo';
              vm.error = (err && err.message) ? ('API unavailable — ' + err.message) : 'Unable to load documents.';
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
            size = ACIP_DEFAULT_PAGE_SIZE || 50;
          }
          vm.pageSize = size;
          vm.page = 1;
          return refresh();
        }

        function open(row) {
          var id = row && (row.id || row.documentId);
          if (id) {
            $state.go('app.documents.viewer', { documentId: id });
          }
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

  function browseList(options) {
    return [
      '$window',
      'ApiService',
      'ACIP_API',
      'ACIP_DEFAULT_PAGE_SIZE',
      function ($window, ApiService, ACIP_API, ACIP_DEFAULT_PAGE_SIZE) {
        var vm = this;
        vm.items = [];
        vm.stats = {};
        vm.isLoading = true;
        vm.error = null;
        vm.searchText = '';
        vm.statusFilter = 'ALL';
        vm.statusOptions = options.statusOptions || [];
        vm.page = 1;
        vm.pageSize = ACIP_DEFAULT_PAGE_SIZE || 50;
        vm.total = 0;
        vm.dataSource = 'unknown';

        vm.refresh = refresh;
        vm.applyFilters = applyFilters;
        vm.setPageSize = setPageSize;
        vm.open = open;
        vm.nextPage = nextPage;
        vm.prevPage = prevPage;

        refresh();

        function refresh() {
          vm.isLoading = true;
          vm.error = null;
          var params = {};
          if (!options.noPaging) {
            params.page = vm.page;
            params.pageSize = vm.pageSize;
          }
          if (vm.searchText) { params.q = vm.searchText; }
          if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

          return ApiService.get(ACIP_API.BASE_URL + options.endpoint, { params: params })
            .then(function (data) {
              vm.items = (data && data.items) || [];
              vm.total = (data && data.total) || vm.items.length;
              vm.stats = (data && data.stats) || {};
              vm.dataSource = vm.items.length ? 'database' : 'empty';
            })
            .catch(function (err) {
              vm.items = [];
              vm.total = 0;
              vm.dataSource = 'demo';
              vm.error = (err && err.message) ? ('API unavailable — ' + err.message) : options.emptyMessage;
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
            size = ACIP_DEFAULT_PAGE_SIZE || 50;
          }
          vm.pageSize = size;
          vm.page = 1;
          return refresh();
        }

        function open(row) {
          if (!row) { return; }
          $window.alert(JSON.stringify(row, null, 2).substring(0, 800));
        }

        function nextPage() {
          if (options.noPaging || vm.page * vm.pageSize >= vm.total) { return; }
          vm.page += 1;
          refresh();
        }

        function prevPage() {
          if (options.noPaging || vm.page <= 1) { return; }
          vm.page -= 1;
          refresh();
        }
      }
    ];
  }
})();
