'use strict';

/**
 * AR Aging — LocalDB via api/browse/aging
 */
angular.module('apexApp')
  .controller('ArAgingController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.buckets = [];
      vm.stats = {};
      vm.asOfDate = null;
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.bucketFilter = 'ALL';
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.selectBucket = selectBucket;
      vm.openInvoice = openInvoice;
      vm.openCustomer = openCustomer;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;
      vm.goInvoices = function () { $state.go('app.billing.invoices'); };
      vm.goPayments = function () { $state.go('app.billing.payments'); };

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

        return ApiService.get(ACIP_API.BASE_URL + '/browse/aging', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.buckets = (data && data.buckets) || [];
            vm.stats = (data && data.stats) || {};
            vm.asOfDate = data && data.asOfDate;
            vm.total = (data && data.total) || vm.items.length;
            vm.dataSource = (vm.stats.openInvoiceCount || vm.items.length) ? 'database' : 'empty';
          })
          .catch(function (err) {
            vm.items = [];
            vm.buckets = [];
            vm.stats = {};
            vm.total = 0;
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load AR aging — ' + err.message)
              : 'Unable to load AR aging.';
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

      function openInvoice(row) {
        if (row && row.id) {
          $state.go('app.billing.invoiceDetail', { invoiceId: row.id });
        }
      }

      function openCustomer(row) {
        if (row && row.customerId) {
          $state.go('app.customers.detail', { customerId: row.customerId });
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
