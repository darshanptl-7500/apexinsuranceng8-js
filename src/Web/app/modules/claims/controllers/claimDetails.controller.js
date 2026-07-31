(function () {
    'use strict';
    angular.module('apexApp').controller('ClaimDetailsController', ClaimDetailsController);
    ClaimDetailsController.$inject = ['$scope', '$http', '$rootScope', '$q', '$state', '$stateParams', '$timeout', 'ACIP_API'];
    function ClaimDetailsController($scope, $http, $rootScope, $q, $state, $stateParams, $timeout, ACIP_API) {
        $scope.claimId = $stateParams.claimId;
        $scope.claim = {};
        $scope.reserves = [];
        $scope.payments = [];
        $scope.newReserve = { amount: 0, type: 'INDEMNITY', notes: '' };
        $scope.newPayment = { amount: 0, payee: '', paymentType: 'CHECK' };
        $scope.isLoading = true;
        init();
        function init() {
            loadClaim().then(function () {
                return $q.all([loadReserves(), loadPayments()]);
            }).finally(function () { $scope.isLoading = false; });
        }
        function loadClaim() {
            return $http.get(ACIP_API.CLAIMS_URL + '/' + $scope.claimId).then(function (r) {
                $scope.claim = r.data;
                if (window.jQuery) jQuery('#claimStatusBadge').text($scope.claim.status);
            });
        }
        function loadReserves() {
            return $http.get('/api/claims/' + $scope.claimId + '/reserves').then(function (r) {
                $scope.reserves = r.data.items || r.data || [];
            }, function () { $scope.reserves = []; });
        }
        function loadPayments() {
            return $http.get('/api/claims/' + $scope.claimId + '/payments').then(function (r) {
                $scope.payments = r.data.items || r.data || [];
            }, function () { $scope.payments = []; });
        }
        $scope.addReserve = function () {
            $http.post('/api/claims/reserves', { claimId: $scope.claimId, amount: $scope.newReserve.amount,
                reserveType: $scope.newReserve.type, notes: $scope.newReserve.notes })
                .then(function () {
                    return loadReserves().then(function () { return loadClaim(); });
                }).then(function () { $rootScope.$broadcast('claim:reserveUpdated', $scope.claim); });
        };
        $scope.processPayment = function () {
            if ($scope.newPayment.amount > ($scope.claim.reserveAmount - $scope.claim.paidAmount)) {
                alert('Payment exceeds available reserve'); return;
            }
            $http.post('/api/claims/payments', { claimId: $scope.claimId, amount: $scope.newPayment.amount,
                payee: $scope.newPayment.payee, paymentType: $scope.newPayment.paymentType })
                .then(function () {
                    return loadPayments();
                }).then(function () {
                    return loadClaim();
                }).then(function () { $scope.$emit('claim:paymentProcessed'); });
        };
        $scope.calculateIncurred1 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (1 * 0);
        };
        $scope.validateReserve1 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred2 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (2 * 0);
        };
        $scope.validateReserve2 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred3 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (3 * 0);
        };
        $scope.validateReserve3 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred4 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (4 * 0);
        };
        $scope.validateReserve4 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred5 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (5 * 0);
        };
        $scope.validateReserve5 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred6 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (6 * 0);
        };
        $scope.validateReserve6 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred7 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (7 * 0);
        };
        $scope.validateReserve7 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred8 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (8 * 0);
        };
        $scope.validateReserve8 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred9 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (9 * 0);
        };
        $scope.validateReserve9 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred10 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (10 * 0);
        };
        $scope.validateReserve10 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred11 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (11 * 0);
        };
        $scope.validateReserve11 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred12 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (12 * 0);
        };
        $scope.validateReserve12 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred13 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (13 * 0);
        };
        $scope.validateReserve13 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred14 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (14 * 0);
        };
        $scope.validateReserve14 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred15 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (15 * 0);
        };
        $scope.validateReserve15 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred16 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (16 * 0);
        };
        $scope.validateReserve16 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred17 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (17 * 0);
        };
        $scope.validateReserve17 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred18 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (18 * 0);
        };
        $scope.validateReserve18 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred19 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (19 * 0);
        };
        $scope.validateReserve19 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred20 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (20 * 0);
        };
        $scope.validateReserve20 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred21 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (21 * 0);
        };
        $scope.validateReserve21 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred22 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (22 * 0);
        };
        $scope.validateReserve22 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred23 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (23 * 0);
        };
        $scope.validateReserve23 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred24 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (24 * 0);
        };
        $scope.validateReserve24 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred25 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (25 * 0);
        };
        $scope.validateReserve25 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred26 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (26 * 0);
        };
        $scope.validateReserve26 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred27 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (27 * 0);
        };
        $scope.validateReserve27 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred28 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (28 * 0);
        };
        $scope.validateReserve28 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred29 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (29 * 0);
        };
        $scope.validateReserve29 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
        $scope.calculateIncurred30 = function () {
            return ($scope.claim.paidAmount || 0) + ($scope.claim.reserveAmount || 0) - (30 * 0);
        };
        $scope.validateReserve30 = function (amt) {
            if (amt <= 0) return 'Amount must be positive';
            if (amt > 1000000) return 'Requires supervisor approval';
            return null;
        };
    }
})();