'use strict';

/**
 * Shared list pager — 50 / 100 / 200 per page.
 *
 *   <acip-list-pager page="vm.page" page-size="vm.pageSize" total="vm.total"
 *                    on-prev="vm.prevPage()" on-next="vm.nextPage()"
 *                    on-page-size-change="vm.setPageSize(size)"></acip-list-pager>
 *
 * Controllers must implement: vm.setPageSize = function (size) { vm.pageSize = size; vm.page = 1; vm.refresh(); }
 */
angular.module('apexApp')
  .constant('ACIP_DEFAULT_PAGE_SIZE', 50)
  .constant('ACIP_PAGE_SIZE_OPTIONS', [50, 100, 200])
  .directive('acipListPager', [
    'ACIP_DEFAULT_PAGE_SIZE',
    'ACIP_PAGE_SIZE_OPTIONS',
    function (ACIP_DEFAULT_PAGE_SIZE, ACIP_PAGE_SIZE_OPTIONS) {
      return {
        restrict: 'E',
        scope: {
          page: '=',
          pageSize: '=',
          total: '=',
          onPrev: '&',
          onNext: '&',
          onPageSizeChange: '&'
        },
        template:
          '<div class="clearfix acip-list-pager" ng-show="total > 0" style="margin-top:12px;">' +
          '  <button type="button" class="btn btn-default btn-sm"' +
          '          ng-click="onPrev()" ng-disabled="page <= 1">Previous</button>' +
          '  <span class="text-muted" style="margin:0 12px;">' +
          '    Page {{ page }} of {{ pageCount }}' +
          '    ({{ rangeStart }}–{{ rangeEnd }} of {{ total | number }})' +
          '  </span>' +
          '  <button type="button" class="btn btn-default btn-sm"' +
          '          ng-click="onNext()" ng-disabled="page * size >= total">Next</button>' +
          '  <label class="text-muted" style="margin-left:16px;font-weight:normal;">' +
          '    Per page' +
          '    <select class="form-control input-sm"' +
          '            style="width:80px;display:inline-block;margin-left:6px;vertical-align:middle;"' +
          '            ng-model="selectedSize"' +
          '            ng-options="opt for opt in sizeOptions track by opt"' +
          '            ng-change="changePageSize()">' +
          '    </select>' +
          '  </label>' +
          '</div>',
        link: function (scope) {
          scope.sizeOptions = ACIP_PAGE_SIZE_OPTIONS.slice();
          scope.selectedSize = normalizeSize(scope.pageSize);
          scope.size = scope.selectedSize;
          scope.pageCount = 0;
          scope.rangeStart = 0;
          scope.rangeEnd = 0;

          scope.changePageSize = function () {
            var size = normalizeSize(scope.selectedSize);
            scope.selectedSize = size;
            scope.size = size;
            // Parent handler must set vm.pageSize / vm.page then reload
            scope.onPageSizeChange({ size: size });
          };

          function normalizeSize(value) {
            var size = parseInt(value, 10);
            if (ACIP_PAGE_SIZE_OPTIONS.indexOf(size) < 0) {
              return ACIP_DEFAULT_PAGE_SIZE;
            }
            return size;
          }

          function recalc() {
            var total = parseInt(scope.total, 10) || 0;
            var size = normalizeSize(scope.pageSize);
            var page = parseInt(scope.page, 10) || 1;
            scope.selectedSize = size;
            scope.size = size;
            scope.pageCount = total > 0 ? Math.ceil(total / size) : 0;
            scope.rangeStart = total > 0 ? ((page - 1) * size) + 1 : 0;
            scope.rangeEnd = total > 0 ? Math.min(page * size, total) : 0;
          }

          scope.$watchGroup(['page', 'pageSize', 'total'], recalc);
          recalc();
        }
      };
    }
  ]);
