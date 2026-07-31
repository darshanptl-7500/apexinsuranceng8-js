'use strict';

/**
 * Shared list workbenches for policies, claims, underwriting queue, invoices.
 */
(function () {
  angular.module('apexApp')
    .controller('PoliciesListController', listControllerFactory({
      endpoint: '/browse/policies',
      workbenchType: 'policy',
      emptyMessage: 'Unable to load policies.'
    }))
    .controller('ClaimsListController', listControllerFactory({
      endpoint: '/browse/claims',
      workbenchType: 'claim',
      emptyMessage: 'Unable to load claims.'
    }))
    .controller('UnderwritingQueueController', listControllerFactory({
      endpoint: '/browse/underwriting/queue',
      workbenchType: 'submission',
      emptyMessage: 'Unable to load underwriting queue.'
    }))
    .controller('InvoicesListController', listControllerFactory({
      endpoint: '/browse/invoices',
      detailState: 'app.billing.invoiceDetail',
      detailParam: 'invoiceId',
      emptyMessage: 'Unable to load invoices.'
    }));

  function listControllerFactory(options) {
    return [
      '$state',
      '$window',
      'ApiService',
      'ACIP_API',
      'ACIP_DEFAULT_PAGE_SIZE',
      function ($state, $window, ApiService, ACIP_API, ACIP_DEFAULT_PAGE_SIZE) {
        var vm = this;

        vm.items = [];
        vm.stats = {};
        vm.isLoading = true;
        vm.error = null;
        vm.searchText = '';
        vm.statusFilter = 'ALL';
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
              vm.error = (err && err.message)
                ? ('API unavailable — ' + err.message)
                : options.emptyMessage;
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
            size = ACIP_DEFAULT_PAGE_SIZE || 50;
          }
          vm.pageSize = size;
          vm.page = 1;
          return refresh();
        }

        function open(row) {
          if (!row) { return; }
          var id = row.id || row.Id;
          if (options.openAlert) {
            $window.alert(
              (row.submissionNumber || row.claimNumber || row.policyNumber || row.invoiceNumber || ('#' + id)) +
              '\nCustomer: ' + (row.customerName || '—') +
              '\nStatus: ' + (row.status || '—') +
              (row.productName ? ('\nProduct: ' + row.productName) : '') +
              (row.brokerName ? ('\nBroker: ' + row.brokerName) : '')
            );
            return;
          }
          if (!id) { return; }
          if (options.workbenchType) {
            $state.go('app.workbench.record', {
              type: options.workbenchType,
              id: id,
              tab: 'overview'
            });
            return;
          }
          if (!options.detailState) { return; }
          var params = {};
          params[options.detailParam] = id;
          $state.go(options.detailState, params);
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
    ];
  }
})();
