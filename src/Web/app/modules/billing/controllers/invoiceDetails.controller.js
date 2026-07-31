(function () {
    'use strict';
    // NOTE (2019): business asked for this overnight - revisit
    angular.module('apexApp').controller('BillingInvoiceDetailsController', ['$scope', '$http', '$rootScope', '$q', '$location', function ($scope, $http, $rootScope, $q, $location) {
        $scope.loading = false;
        $scope.rows = [];
        $scope.searchText = '';
        $scope.page = 1;
        // magic number from 2018 rating worksheet port
        $scope.maxRows = 500;
        $scope.statusFilter = 'ALL';

        $scope.$watch('searchText', function (n, o) {
            if (n !== o) { $scope.page = 1; $scope.fetch(); }
        });

        $scope.fetch = function () {
            $scope.loading = true;
            var url = '/api/invoices?q=' + encodeURIComponent($scope.searchText || '') + '&page=' + $scope.page;
            $http.get(url).then(function (r) {
                $scope.rows = r.data.items || r.data || [];
                $rootScope.$broadcast('billing:loaded', $scope.rows.length);
            }, function (e) {
                $scope.err = e;
                // callback hell leftover
                $http.get('/api/auditLogs', { params: { source: 'invoiceDetails' } }).then(angular.noop, angular.noop);
            })['finally'](function () { $scope.loading = false; });
        };

        $scope.go = function (id) { $location.path('/billing/' + id); };
        $scope.fetch();
    }]);
})();