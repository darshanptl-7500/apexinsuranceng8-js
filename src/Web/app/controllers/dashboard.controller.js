'use strict';

/**
 * DashboardController - Modern controllerAs pattern
 * Demo stub data is opt-in only (?demo=1 or ACIP_FEATURE_FLAGS.ENABLE_DASHBOARD_DEMO_FALLBACK).
 */
angular.module('apexApp')
  .controller('DashboardController', [
    '$state',
    '$location',
    '$window',
    '$timeout',
    'SessionService',
    'ApiService',
    'ACIP_API',
    'ACIP_FEATURE_FLAGS',
    function ($state, $location, $window, $timeout, SessionService, ApiService, ACIP_API, ACIP_FEATURE_FLAGS) {

      var vm = this;
      var chartInstances = [];

      vm.user = SessionService.getUser() || {};
      vm.dashboardType = getDashboardType();
      vm.stats = {};
      vm.queue = [];
      vm.filteredQueue = [];
      vm.recentActivity = [];
      vm.charts = {};
      vm.isLoading = true;
      vm.isCreating = false;
      vm.error = null;
      vm.searchText = '';
      vm.statusFilter = 'ALL';
      vm.dataSource = 'unknown';
      vm.demoMode = isDemoModeEnabled();

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.navigateTo = navigateTo;
      vm.openSubmission = openSubmission;
      vm.assignToMe = assignToMe;
      vm.createSubmission = createSubmission;
      vm.openClaim = openClaim;
      vm.assignClaim = assignClaim;
      vm.createClaim = createClaim;
      vm.openBroker = openBroker;
      vm.createQuote = createQuote;
      vm.createQuoteForBroker = createQuoteForBroker;
      vm.openTask = openTask;
      vm.assignTask = assignTask;
      vm.completeTask = completeTask;
      vm.createTask = createTask;

      init();

      function init() {
        refresh();
      }

      function isDemoModeEnabled() {
        var params = $location.search() || {};
        if (params.demo === '1' || params.demo === 'true') {
          return true;
        }
        try {
          if ($window.localStorage && $window.localStorage.getItem('acip_dashboard_demo') === '1') {
            return true;
          }
        } catch (e) { /* ignore */ }
        return !!(ACIP_FEATURE_FLAGS && ACIP_FEATURE_FLAGS.ENABLE_DASHBOARD_DEMO_FALLBACK);
      }

      function getDashboardType() {
        var stateName = $state.current.name || '';
        if (stateName.indexOf('executive') > -1) { return 'executive'; }
        if (stateName.indexOf('underwriter') > -1) { return 'underwriter'; }
        if (stateName.indexOf('claims') > -1) { return 'claims'; }
        if (stateName.indexOf('broker') > -1) { return 'broker'; }
        if (stateName.indexOf('workQueue') > -1) { return 'workQueue'; }
        return 'default';
      }

      function emptyStats() {
        return {};
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        vm.demoMode = isDemoModeEnabled();
        destroyCharts();

        return ApiService.get(ACIP_API.BASE_URL + '/dashboard/' + vm.dashboardType)
          .then(function (data) {
            vm.stats = (data && data.stats) ? data.stats : emptyStats();
            vm.queue = (data && data.queue) ? data.queue : [];
            vm.recentActivity = (data && data.recentActivity) ? data.recentActivity : [];
            vm.charts = (data && data.charts) ? data.charts : {};
            vm.dataSource = (vm.queue && vm.queue.length) ? 'database' : 'empty';
            applyFilters();
          })
          .catch(function (err) {
            var message = (err && err.message) ? err.message : 'Dashboard API unavailable.';
            if (vm.demoMode) {
              vm.stats = getStubStats();
              vm.queue = getStubQueue();
              vm.recentActivity = getStubActivity();
              vm.charts = getStubExecutiveCharts();
              vm.dataSource = 'demo';
              vm.error = 'API unavailable — showing opt-in demo data. (' + message + ')';
            } else {
              vm.stats = emptyStats();
              vm.queue = [];
              vm.recentActivity = [];
              vm.charts = {};
              vm.dataSource = 'error';
              vm.error = 'Unable to load dashboard from the database. ' + message +
                ' Retry, or enable demo mode with ?demo=1.';
            }
            applyFilters();
          })
          .finally(function () {
            vm.isLoading = false;
            if (vm.dashboardType === 'executive') {
              $timeout(renderExecutiveCharts, 60);
            }
          });
      }

      function destroyCharts() {
        chartInstances.forEach(function (c) {
          try { c.destroy(); } catch (e) { /* ignore */ }
        });
        chartInstances = [];
      }

      function palette(i) {
        var colors = ['#0a7a74', '#c45c3a', '#2f5d8c', '#1b7a4c', '#8b5e3c', '#5c6b7a', '#b08d57', '#3d7ea6'];
        return colors[i % colors.length];
      }

      function getStubExecutiveCharts() {
        return {
          byProduct: [
            { productCode: 'CGL', productName: 'CGL', writtenPremium: 8500000, policyCount: 120 },
            { productCode: 'PROP', productName: 'Property', writtenPremium: 6200000, policyCount: 80 }
          ],
          claimsByStatus: [
            { status: 'Open', count: 220 },
            { status: 'Closed', count: 880 },
            { status: 'Litigation', count: 40 }
          ],
          uwByStatus: [
            { status: 'PENDING', count: 18 },
            { status: 'IN_REVIEW', count: 9 },
            { status: 'REFERRED', count: 5 }
          ],
          topBrokers: (vm.queue || []).slice(0, 8)
        };
      }

      function renderExecutiveCharts(attempt) {
        if (typeof Chart === 'undefined' || vm.dashboardType !== 'executive') { return; }
        destroyCharts();

        var productEl = document.getElementById('execChartProduct');
        var brokerEl = document.getElementById('execChartBroker');
        var claimsEl = document.getElementById('execChartClaims');
        var uwEl = document.getElementById('execChartUw');
        if (!productEl || !brokerEl || !claimsEl || !uwEl) {
          // Canvas may not be in DOM yet right after ng-if flips — retry briefly
          attempt = attempt || 0;
          if (attempt < 5) {
            $timeout(function () { renderExecutiveCharts(attempt + 1); }, 80);
          }
          return;
        }

        var byProduct = vm.charts.byProduct || [];
        var topBrokers = vm.charts.topBrokers || vm.filteredQueue || [];
        var claimsByStatus = vm.charts.claimsByStatus || [];
        var uwByStatus = vm.charts.uwByStatus || [];

        chartInstances.push(new Chart(productEl.getContext('2d'), {
          type: 'doughnut',
          data: {
            labels: byProduct.map(function (x) { return x.productCode; }),
            datasets: [{
              data: byProduct.map(function (x) { return x.writtenPremium || 0; }),
              backgroundColor: byProduct.map(function (_, i) { return palette(i); }),
              borderWidth: 0
            }]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            legend: { position: 'right' },
            title: { display: true, text: 'Written premium by product', fontSize: 13 }
          }
        }));

        chartInstances.push(new Chart(brokerEl.getContext('2d'), {
          type: 'horizontalBar',
          data: {
            labels: topBrokers.slice(0, 8).map(function (x) { return x.brokerCode; }),
            datasets: [{
              label: 'Written premium',
              data: topBrokers.slice(0, 8).map(function (x) { return x.writtenPremium || 0; }),
              backgroundColor: topBrokers.slice(0, 8).map(function (_, i) { return palette(i); })
            }]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            legend: { display: false },
            title: { display: true, text: 'Top brokers by premium', fontSize: 13 },
            scales: { xAxes: [{ ticks: { beginAtZero: true } }] }
          }
        }));

        chartInstances.push(new Chart(claimsEl.getContext('2d'), {
          type: 'doughnut',
          data: {
            labels: claimsByStatus.map(function (x) { return x.status; }),
            datasets: [{
              data: claimsByStatus.map(function (x) { return x.count || 0; }),
              backgroundColor: claimsByStatus.map(function (_, i) { return palette(i); }),
              borderWidth: 0
            }]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            legend: { position: 'right' },
            title: { display: true, text: 'Claims by status', fontSize: 13 }
          }
        }));

        chartInstances.push(new Chart(uwEl.getContext('2d'), {
          type: 'bar',
          data: {
            labels: uwByStatus.map(function (x) { return x.status; }),
            datasets: [{
              label: 'Submissions',
              data: uwByStatus.map(function (x) { return x.count || 0; }),
              backgroundColor: uwByStatus.map(function (_, i) { return palette(i); })
            }]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            legend: { display: false },
            title: { display: true, text: 'UW pipeline by status', fontSize: 13 },
            scales: { yAxes: [{ ticks: { beginAtZero: true, precision: 0 } }] }
          }
        }));
      }

      function applyFilters() {
        var term = (vm.searchText || '').toLowerCase();
        var status = vm.statusFilter || 'ALL';
        vm.filteredQueue = (vm.queue || []).filter(function (row) {
          if (status !== 'ALL' && row.status !== status) {
            return false;
          }
          if (!term) {
            return true;
          }
          return [
            row.submissionNumber,
            row.claimNumber,
            row.brokerCode,
            row.brokerName,
            row.customerName,
            row.brokerName,
            row.productName,
            row.policyNumber,
            row.claimType,
            row.licenseState,
            row.taskCode,
            row.taskName,
            row.entityType,
            row.assignedTo,
            row.status
          ].join(' ').toLowerCase().indexOf(term) > -1;
        });
      }

      function openSubmission(row) {
        if (!row) { return; }
        if (row.id) {
          $state.go('app.underwriting.submission', { submissionId: row.id });
          return;
        }
        $window.alert(
          'Submission ' + row.submissionNumber + '\n' +
          'Customer: ' + row.customerName + '\n' +
          'Product: ' + row.productName + '\n' +
          'Status: ' + row.status + '\n' +
          'Priority: ' + row.priority
        );
      }

      function openClaim(row) {
        if (!row) { return; }
        if (row.id) {
          $state.go('app.claims.detail', { claimId: row.id });
          return;
        }
        $window.alert(
          'Claim ' + row.claimNumber + '\n' +
          'Customer: ' + row.customerName + '\n' +
          'Policy: ' + row.policyNumber + '\n' +
          'Type: ' + row.claimType + '\n' +
          'Status: ' + row.status + '\n' +
          'Reserved: ' + row.totalReserved + '\n' +
          'Incurred: ' + row.totalIncurred
        );
      }

      function assignToMe(row) {
        if (!row || row._busy) { return; }
        row._busy = true;
        ApiService.post(ACIP_API.BASE_URL + '/dashboard/underwriter/queue/' + row.id + '/assign', {})
          .then(function () {
            row.status = 'IN_REVIEW';
            if (vm.stats && angular.isNumber(vm.stats.pendingSubmissions) && vm.stats.pendingSubmissions > 0) {
              vm.stats.pendingSubmissions -= 1;
            }
            if (vm.stats && angular.isNumber(vm.stats.inReview)) {
              vm.stats.inReview += 1;
            }
            applyFilters();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to assign submission.';
          })
          .finally(function () {
            row._busy = false;
          });
      }

      function assignClaim(row) {
        if (!row || row._busy) { return; }
        row._busy = true;
        ApiService.post(ACIP_API.BASE_URL + '/dashboard/claims/queue/' + row.id + '/assign', {})
          .then(function () {
            row.status = row.status === 'Closed' ? row.status : 'Open';
            applyFilters();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to assign claim.';
          })
          .finally(function () {
            row._busy = false;
          });
      }

      function createSubmission() {
        $state.go('app.dashboard.newSubmission');
      }

      function createClaim() {
        $state.go('app.claims.create');
      }

      function openBroker(row) {
        if (!row) { return; }
        if (row.id) {
          $state.go('app.brokers.detail', { brokerId: row.id });
          return;
        }
        $window.alert(
          'Broker ' + row.brokerCode + '\n' +
          'Name: ' + row.brokerName + '\n' +
          'State: ' + row.licenseState + '\n' +
          'Status: ' + row.status + '\n' +
          'Policies: ' + row.policyCount + '\n' +
          'Written premium: ' + row.writtenPremium + '\n' +
          'Renewals due (90d): ' + row.renewalDueCount
        );
      }

      function openTask(row) {
        if (!row) { return; }
        var type = String(row.entityType || '').toLowerCase();
        var wb = null;
        if (type === 'customer' || type === 'customers') { wb = 'customer'; }
        else if (type === 'policy' || type === 'policies') { wb = 'policy'; }
        else if (type === 'claim' || type === 'claims') { wb = 'claim'; }
        else if (type === 'submission' || type === 'submissions') { wb = 'submission'; }

        if (wb && row.entityId) {
          $state.go('app.workbench.record', { type: wb, id: row.entityId, tab: 'overview' });
          return;
        }
        $state.go('app.workflow.tasks');
      }

      function assignTask(row) {
        if (!row || row._busy || row.status === 'Completed') { return; }
        row._busy = true;
        ApiService.post(ACIP_API.BASE_URL + '/dashboard/workQueue/tasks/' + row.id + '/assign', {})
          .then(function () {
            row.status = 'Assigned';
            applyFilters();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to assign task.';
          })
          .finally(function () {
            row._busy = false;
          });
      }

      function completeTask(row) {
        if (!row || row._busy || row.status === 'Completed') { return; }
        row._busy = true;
        ApiService.post(ACIP_API.BASE_URL + '/dashboard/workQueue/tasks/' + row.id + '/complete', {})
          .then(function () {
            row.status = 'Completed';
            row.isOverdue = false;
            if (vm.stats && angular.isNumber(vm.stats.myTasks) && vm.stats.myTasks > 0) {
              vm.stats.myTasks -= 1;
            }
            if (vm.stats && angular.isNumber(vm.stats.completedThisWeek)) {
              vm.stats.completedThisWeek += 1;
            }
            applyFilters();
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to complete task.';
          })
          .finally(function () {
            row._busy = false;
          });
      }

      function createTask() {
        $state.go('app.dashboard.newTask');
      }

      function createQuote() {
        $state.go('app.dashboard.newQuote');
      }

      function createQuoteForBroker(row) {
        if (row && row.id) {
          $state.go('app.dashboard.newQuote', { brokerId: row.id });
          return;
        }
        $state.go('app.dashboard.newQuote');
      }

      function navigateTo(state, params) {
        $state.go(state, params || {});
      }

      function getStubStats() {
        var stubs = {
          executive: { totalPremium: 45200000, activePolicies: 12847, lossRatio: 62.3, openClaims: 342 },
          underwriter: { pendingSubmissions: 3, inReview: 2, approvedToday: 1, declinedToday: 1, referred: 1, totalOpen: 8 },
          claims: { openClaims: 156, pendingReview: 34, closedClaims: 40, totalClaims: 230, totalIncurred: 2400000, avgResolutionDays: 18 },
          broker: { activeBrokers: 8, activePolicies: 120, renewalDue: 15, writtenPremium: 1250000, activeQuotes: 8, boundThisMonth: 3, commissionYTD: 150000 },
          workQueue: { myTasks: 7, overdue: 2, dueToday: 3, completedThisWeek: 12 }
        };
        return stubs[vm.dashboardType] || stubs.underwriter;
      }

      function getStubActivity() {
        if (vm.dashboardType === 'claims') {
          return [
            { id: 1, type: 'claim', description: 'CLM-2026-2001 — Harbor Logistics LLC (Open)', timestamp: new Date().toISOString() }
          ];
        }
        return [
          { id: 1, type: 'submission', description: 'SUB-2026-1001 — Harbor Logistics LLC (PENDING)', timestamp: new Date().toISOString() }
        ];
      }

      function getStubQueue() {
        if (vm.dashboardType === 'claims') {
          return [
            { id: 2001, claimNumber: 'CLM-2026-2001', customerName: 'Harbor Logistics LLC', policyNumber: 'POL-1001', claimType: 'Property', status: 'Open', priority: 'High', reportedDate: new Date().toISOString(), totalReserved: 50000, totalIncurred: 45000 }
          ];
        }
        if (vm.dashboardType === 'broker') {
          return [
            { id: 1, brokerCode: 'BRK-001', brokerName: 'Apex Brokerage Partners', licenseState: 'TX', status: 'Active', priority: 'High', policyCount: 42, writtenPremium: 1250000, renewalDueCount: 6, appointmentDate: new Date().toISOString() }
          ];
        }
        if (vm.dashboardType === 'workQueue') {
          return [
            { id: 1, taskCode: 'TASK-DEMO-0001', taskName: 'Review submission clearance', entityType: 'Submission', entityId: 1001, status: 'Pending', priority: 'High', dueDate: new Date().toISOString(), assignedTo: null, isOverdue: true, createdDate: new Date().toISOString() }
          ];
        }
        if (vm.dashboardType === 'executive') {
          return [
            { id: 1, brokerCode: 'BRK-001', brokerName: 'Apex Brokerage Partners', policyCount: 42, writtenPremium: 1250000, status: 'Active' }
          ];
        }
        return [
          { id: 1001, submissionNumber: 'SUB-2026-1001', customerName: 'Harbor Logistics LLC', brokerName: 'Apex Brokerage Partners', productName: 'Commercial Package', status: 'PENDING', priority: 'High', receivedDate: new Date().toISOString(), effectiveDate: new Date().toISOString() }
        ];
      }
    }
  ]);
