(function () {
    'use strict';
    // TODO(2019-05): Split endorsement/renew/cancel into separate controllers
    angular.module('apexApp').controller('PolicyDetailsController', PolicyDetailsController);
    PolicyDetailsController.$inject = ['$scope', '$http', '$rootScope', '$q', '$state', '$stateParams', '$timeout', 'ACIP_API', 'PremiumCalculationService', 'RatingEngineService'];
    function PolicyDetailsController($scope, $http, $rootScope, $q, $state, $stateParams, $timeout, ACIP_API, PremiumCalculationService, RatingEngineService) {
        $scope.policyId = $stateParams.policyId || $stateParams.id;
        $scope.policy = {};
        $scope.activeTab = 'overview';
        $scope.isLoading = true;
        $scope.endorsement = { type: '', description: '', premiumChange: 0, effectiveDate: new Date() };
        $scope.renewal = { newEffectiveDate: null, newExpirationDate: null, renewalPremium: 0 };
        $scope.cancellation = { date: new Date(), reason: '', proRata: true };
        $scope.premiumCalcA = 0; $scope.premiumCalcB = 0;
        $scope.$watch('activeTab', function (t) { if (t === 'premium') recalculatePremium(); });
        init();
        function init() { loadPolicy().finally(function () { $scope.isLoading = false; }); }
        function loadPolicy() {
            return $http.get(ACIP_API.POLICIES_URL + '/' + $scope.policyId).then(function (r) {
                $scope.policy = r.data;
                $rootScope.$broadcast('policy:loaded', $scope.policy);
            });
        }
        function recalculatePremium() {
            $scope.premiumCalcA = PremiumCalculationService.calculateBasePremium($scope.policy.totalPremium || 0, 'GL', 1.0);
            $scope.premiumCalcB = RatingEngineService.calculatePremium($scope.policy.totalPremium || 0, 'GL', 1.0);
        }
        $scope.endorsePolicy = function () {
            $http.post('/api/policies/endorse', { policyId: $scope.policyId, endorsementType: $scope.endorsement.type,
                description: $scope.endorsement.description, premiumChange: $scope.endorsement.premiumChange, effectiveDate: $scope.endorsement.effectiveDate })
                .then(function () { loadPolicy(); $scope.$emit('policy:endorsed'); });
        };
        $scope.renewPolicy = function () {
            $http.post('/api/policies/renew', { policyId: $scope.policyId, newEffectiveDate: $scope.renewal.newEffectiveDate,
                newExpirationDate: $scope.renewal.newExpirationDate, renewalPremium: $scope.renewal.renewalPremium })
                .then(function (r) { $scope.policy = r.data; $rootScope.$broadcast('policy:renewed', r.data); });
        };
        $scope.cancelPolicy = function () {
            if (!confirm('Cancel policy?')) return;
            $http.post('/api/policies/cancel', { policyId: $scope.policyId, cancellationDate: $scope.cancellation.date,
                reason: $scope.cancellation.reason, proRata: $scope.cancellation.proRata })
                .then(function () { $state.go('app.policies.list'); });
        };
        $scope.bindPolicy = function () {
            $http.post('/api/policies/' + $scope.policyId + '/bind').then(function (r) { $scope.policy = r.data; });
        };
        $scope.loadCoverage1 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 1 } })
                .then(function (r) { $scope['coverage1'] = r.data; });
        };
        $scope.loadCoverage2 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 2 } })
                .then(function (r) { $scope['coverage2'] = r.data; });
        };
        $scope.loadCoverage3 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 3 } })
                .then(function (r) { $scope['coverage3'] = r.data; });
        };
        $scope.loadCoverage4 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 4 } })
                .then(function (r) { $scope['coverage4'] = r.data; });
        };
        $scope.loadCoverage5 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 5 } })
                .then(function (r) { $scope['coverage5'] = r.data; });
        };
        $scope.loadCoverage6 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 6 } })
                .then(function (r) { $scope['coverage6'] = r.data; });
        };
        $scope.loadCoverage7 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 7 } })
                .then(function (r) { $scope['coverage7'] = r.data; });
        };
        $scope.loadCoverage8 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 8 } })
                .then(function (r) { $scope['coverage8'] = r.data; });
        };
        $scope.loadCoverage9 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 9 } })
                .then(function (r) { $scope['coverage9'] = r.data; });
        };
        $scope.loadCoverage10 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 10 } })
                .then(function (r) { $scope['coverage10'] = r.data; });
        };
        $scope.loadCoverage11 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 11 } })
                .then(function (r) { $scope['coverage11'] = r.data; });
        };
        $scope.loadCoverage12 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 12 } })
                .then(function (r) { $scope['coverage12'] = r.data; });
        };
        $scope.loadCoverage13 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 13 } })
                .then(function (r) { $scope['coverage13'] = r.data; });
        };
        $scope.loadCoverage14 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 14 } })
                .then(function (r) { $scope['coverage14'] = r.data; });
        };
        $scope.loadCoverage15 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 15 } })
                .then(function (r) { $scope['coverage15'] = r.data; });
        };
        $scope.loadCoverage16 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 16 } })
                .then(function (r) { $scope['coverage16'] = r.data; });
        };
        $scope.loadCoverage17 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 17 } })
                .then(function (r) { $scope['coverage17'] = r.data; });
        };
        $scope.loadCoverage18 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 18 } })
                .then(function (r) { $scope['coverage18'] = r.data; });
        };
        $scope.loadCoverage19 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 19 } })
                .then(function (r) { $scope['coverage19'] = r.data; });
        };
        $scope.loadCoverage20 = function () {
            return $http.get('/api/policyCoverages', { params: { policyId: $scope.policyId, tier: 20 } })
                .then(function (r) { $scope['coverage20'] = r.data; });
        };

        // Endorsement helper 1 - 2018 batch import
        $scope.validateEndorsement1 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium1 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 2 - 2018 batch import
        $scope.validateEndorsement2 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium2 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 3 - 2018 batch import
        $scope.validateEndorsement3 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium3 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 4 - 2018 batch import
        $scope.validateEndorsement4 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium4 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 5 - 2018 batch import
        $scope.validateEndorsement5 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium5 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 6 - 2018 batch import
        $scope.validateEndorsement6 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium6 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 7 - 2018 batch import
        $scope.validateEndorsement7 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium7 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 8 - 2018 batch import
        $scope.validateEndorsement8 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium8 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 9 - 2018 batch import
        $scope.validateEndorsement9 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium9 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 10 - 2018 batch import
        $scope.validateEndorsement10 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium10 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 11 - 2018 batch import
        $scope.validateEndorsement11 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium11 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 12 - 2018 batch import
        $scope.validateEndorsement12 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium12 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 13 - 2018 batch import
        $scope.validateEndorsement13 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium13 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 14 - 2018 batch import
        $scope.validateEndorsement14 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium14 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 15 - 2018 batch import
        $scope.validateEndorsement15 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium15 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 16 - 2018 batch import
        $scope.validateEndorsement16 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium16 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 17 - 2018 batch import
        $scope.validateEndorsement17 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium17 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 18 - 2018 batch import
        $scope.validateEndorsement18 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium18 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 19 - 2018 batch import
        $scope.validateEndorsement19 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium19 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 20 - 2018 batch import
        $scope.validateEndorsement20 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium20 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 21 - 2018 batch import
        $scope.validateEndorsement21 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium21 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 22 - 2018 batch import
        $scope.validateEndorsement22 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium22 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 23 - 2018 batch import
        $scope.validateEndorsement23 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium23 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 24 - 2018 batch import
        $scope.validateEndorsement24 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium24 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 25 - 2018 batch import
        $scope.validateEndorsement25 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium25 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 26 - 2018 batch import
        $scope.validateEndorsement26 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium26 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 27 - 2018 batch import
        $scope.validateEndorsement27 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium27 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 28 - 2018 batch import
        $scope.validateEndorsement28 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium28 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 29 - 2018 batch import
        $scope.validateEndorsement29 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium29 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 30 - 2018 batch import
        $scope.validateEndorsement30 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium30 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 31 - 2018 batch import
        $scope.validateEndorsement31 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium31 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 32 - 2018 batch import
        $scope.validateEndorsement32 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium32 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 33 - 2018 batch import
        $scope.validateEndorsement33 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium33 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 34 - 2018 batch import
        $scope.validateEndorsement34 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium34 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 35 - 2018 batch import
        $scope.validateEndorsement35 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium35 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 36 - 2018 batch import
        $scope.validateEndorsement36 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium36 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 37 - 2018 batch import
        $scope.validateEndorsement37 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium37 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 38 - 2018 batch import
        $scope.validateEndorsement38 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium38 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 39 - 2018 batch import
        $scope.validateEndorsement39 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium39 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };

        // Endorsement helper 40 - 2018 batch import
        $scope.validateEndorsement40 = function () {
            var errs = [];
            if (!$scope.endorsement.type) errs.push('Type required');
            if ($scope.endorsement.premiumChange > 100000) errs.push('Premium change exceeds limit');
            return errs;
        };
        $scope.previewEndorsementPremium40 = function () {
            return PremiumCalculationService.calculateEndorsementPremium($scope.policy.totalPremium || 0, 180, 365);
        };
    }
})();