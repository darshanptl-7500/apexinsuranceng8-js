'use strict';

/**
 * Notification Center — LocalDB via api/browse/notifications
 */
angular.module('apexApp')
  .controller('NotificationCenterController', [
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
      vm.statusFilter = 'ALL';
      vm.statusOptions = ['Unread', 'Read'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.selected = null;
      vm.busyId = null;

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.select = select;
      vm.openEntity = openEntity;
      vm.markRead = markRead;
      vm.markAllRead = markAllRead;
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
        if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/notifications', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.dataSource = vm.items.length || (vm.stats.totalNotifications > 0) ? 'database' : 'empty';
            if (vm.selected) {
              var still = vm.items.filter(function (r) { return r.id === vm.selected.id; })[0];
              vm.selected = still || null;
            }
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load notifications — ' + err.message)
              : 'Unable to load notifications.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.page = 1;
        vm.selected = null;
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

      function select(row) {
        vm.selected = row;
        if (row && !row.isRead) {
          markRead(row, true);
        }
      }

      function openEntity(row) {
        if (!row || !row.entityType || !row.entityId) { return; }
        var t = String(row.entityType).toLowerCase();
        var workbenchTypes = { customer: 1, policy: 1, claim: 1, submission: 1 };
        if (workbenchTypes[t]) {
          $state.go('app.workbench.record', { type: t, id: row.entityId, tab: 'overview' });
          return;
        }
        if (t === 'invoice') {
          $state.go('app.billing.invoiceDetail', { invoiceId: row.entityId });
        } else if (t === 'document') {
          $state.go('app.documents.viewer', { documentId: row.entityId });
        }
      }

      function markRead(row, silent) {
        if (!row || !row.id || row.isRead || vm.busyId) { return; }
        vm.busyId = row.id;
        ApiService.post(ACIP_API.BASE_URL + '/browse/notifications/' + row.id + '/read', {})
          .then(function () {
            row.isRead = true;
            row.status = 'Read';
            row.readDate = new Date();
            if (vm.stats.unread > 0) { vm.stats.unread -= 1; }
            if (vm.stats.read != null) { vm.stats.read += 1; }
          })
          .catch(function (err) {
            if (!silent) {
              vm.error = (err && err.message) || 'Unable to mark as read.';
            }
          })
          .finally(function () { vm.busyId = null; });
      }

      function markAllRead() {
        if (vm.busyId) { return; }
        vm.busyId = 'all';
        ApiService.post(ACIP_API.BASE_URL + '/browse/notifications/read-all', {})
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to mark all as read.';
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
