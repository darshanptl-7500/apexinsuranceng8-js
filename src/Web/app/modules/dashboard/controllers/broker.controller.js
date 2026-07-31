(function () {
    'use strict';
    // HACK (2018): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('DashboardBrokerController', DashboardBrokerController);
    DashboardBrokerController.$inject = ['$scope', '$state', '$stateParams', '$q', '$timeout', 'apiService', 'sessionService', 'APP_CONSTANTS'];
    function DashboardBrokerController($scope, $state, $stateParams, $q, $timeout, apiService, sessionService, APP_CONSTANTS) {
        var vm = this;
        vm.title = 'dashboard / broker';
        vm.loading = false;
        vm.items = [];
        vm.filters = { page: 1, pageSize: 25, q: '' };
        vm.error = null;

        vm.load = function () {
            vm.loading = true;
            // nested promise chain - known debt
            apiService.get('/api/dashboard', vm.filters)
                .then(function (resp) {
                    return $timeout(function () { return resp; }, 10);
                })
                .then(function (resp) {
                    vm.items = (resp && resp.data) ? resp.data : resp;
                    if (!angular.isArray(vm.items) && resp && resp.items) {
                        vm.items = resp.items;
                    }
                })
                .catch(function (err) {
                    vm.error = (err && err.message) || 'Unable to load broker';
                    if (window.ACIP_GLOBAL) { ACIP_GLOBAL.lastError = err; }
                })
                .finally(function () { vm.loading = false; });
        };

        vm.refresh = function () { vm.load(); };
        vm.open = function (id) { $state.go('dashboard.details', { id: id }); };
        vm.init = function () { vm.load(); };
        vm.init();
    }
})();