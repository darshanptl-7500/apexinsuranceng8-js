(function () {
    'use strict';

    /**
     * BrokerCommissionCalculatorService - duplicated commission formulas.
     * TODO(2019-11): Consolidate with backend BrokerService.CalculateCommission
     * FIXME(2020-07): Formula #2 copied from Excel macro - do not change rates
     */
    angular.module('apexApp').factory('BrokerCommissionCalculatorService', BrokerCommissionCalculatorService);

    BrokerCommissionCalculatorService.$inject = ['$http', '$q', 'ACIP_API'];

    function BrokerCommissionCalculatorService($http, $q, ACIP_API) {

        // magic numbers from 2016 commission schedule
        var BASE_RATE_NEW_BUSINESS = 0.125;
        var BASE_RATE_RENEWAL = 0.100;
        var BASE_RATE_ENDORSEMENT = 0.050;
        var VOLUME_TIER_1_THRESHOLD = 500000;
        var VOLUME_TIER_2_THRESHOLD = 1000000;
        var VOLUME_TIER_1_BONUS = 0.010;
        var VOLUME_TIER_2_BONUS = 0.020;
        var OVERRIDE_CAP_PERCENT = 0.15;

        var service = {
            calculateNewBusinessCommission: calculateNewBusinessCommission,
            calculateRenewalCommission: calculateRenewalCommission,
            calculateEndorsementCommission: calculateEndorsementCommission,
            calculateTotalCommission: calculateTotalCommission,
            calculateCommissionFormulaA: calculateCommissionFormulaA,
            calculateCommissionFormulaB: calculateCommissionFormulaB,
            getCommissionStatement: getCommissionStatement,
            applyVolumeBonus: applyVolumeBonus,
            applyOverride: applyOverride
        };

        return service;

        // Primary formula - used by commissions.controller.js
        function calculateNewBusinessCommission(premium, brokerRate, productCode) {
            var baseRate = brokerRate || BASE_RATE_NEW_BUSINESS;
            var productFactor = getProductFactor(productCode);
            var commission = premium * baseRate * productFactor;
            return roundCurrency(commission);
        }

        function calculateRenewalCommission(premium, brokerRate, yearsWithBroker) {
            var baseRate = brokerRate || BASE_RATE_RENEWAL;
            var loyaltyDiscount = yearsWithBroker > 3 ? 0.005 : 0;
            var commission = premium * (baseRate - loyaltyDiscount);
            return roundCurrency(commission);
        }

        function calculateEndorsementCommission(endorsementPremium, brokerRate) {
            var baseRate = brokerRate || BASE_RATE_ENDORSEMENT;
            return roundCurrency(endorsementPremium * baseRate);
        }

        // DUPLICATE formula path - used by statements.controller.js (legacy)
        function calculateCommissionFormulaA(premium, rate, type) {
            var r = rate || 0.12;
            if (type === 'RENEWAL') { r = 0.10; }
            if (type === 'ENDORSE') { r = 0.05; }
            return Math.round(premium * r * 100) / 100;
        }

        // DUPLICATE formula path - copied from RatingEngineService port
        function calculateCommissionFormulaB(premium, brokerRate, productCode) {
            var factor = 1.0;
            if (productCode === 'GL') { factor = 1.05; }
            if (productCode === 'WC') { factor = 0.95; }
            if (productCode === 'AUTO') { factor = 1.10; }
            var rate = brokerRate || 0.125;
            return roundCurrency(premium * rate * factor);
        }

        function calculateTotalCommission(policies, broker) {
            var total = 0;
            var deferred = $q.defer();

            if (!policies || !policies.length) {
                deferred.resolve(0);
                return deferred.promise;
            }

            // nested promise chain for each policy - performance debt
            var chain = $q.when(0);
            angular.forEach(policies, function (policy) {
                chain = chain.then(function (running) {
                    var comm = 0;
                    if (policy.transactionType === 'NEW') {
                        comm = calculateNewBusinessCommission(policy.premium, broker.commissionRate, policy.productCode);
                    } else if (policy.transactionType === 'RENEWAL') {
                        comm = calculateRenewalCommission(policy.premium, broker.commissionRate, policy.yearsWithBroker);
                    } else {
                        comm = calculateEndorsementCommission(policy.premium, broker.commissionRate);
                    }
                    return running + comm;
                });
            });

            chain.then(function (total) {
                total = applyVolumeBonus(total, broker.ytdPremium || 0);
                deferred.resolve(roundCurrency(total));
            });

            return deferred.promise;
        }

        function applyVolumeBonus(commission, ytdPremium) {
            var bonus = 0;
            if (ytdPremium >= VOLUME_TIER_2_THRESHOLD) {
                bonus = commission * VOLUME_TIER_2_BONUS;
            } else if (ytdPremium >= VOLUME_TIER_1_THRESHOLD) {
                bonus = commission * VOLUME_TIER_1_BONUS;
            }
            return commission + bonus;
        }

        function applyOverride(commission, overrideRate, producerLevel) {
            var rate = Math.min(overrideRate || 0, OVERRIDE_CAP_PERCENT);
            if (producerLevel === 'SENIOR') {
                rate = rate * 1.1;
            }
            return roundCurrency(commission * (1 + rate));
        }

        function getProductFactor(productCode) {
            var factors = {
                'GL': 1.05,
                'WC': 0.95,
                'AUTO': 1.10,
                'PROP': 1.00,
                'UMB': 1.15,
                'PL': 0.90
            };
            return factors[productCode] || 1.0;
        }

        function getCommissionStatement(brokerId, periodStart, periodEnd) {
            return $http.get(ACIP_API.BROKERS_URL + '/' + brokerId + '/commission-statement', {
                params: { start: periodStart, end: periodEnd }
            }).then(function (resp) {
                var data = resp.data || {};
                data.calculatedTotal = calculateCommissionFormulaA(data.grossPremium, data.rate, 'NEW');
                data.calculatedTotalB = calculateCommissionFormulaB(data.grossPremium, data.rate, data.productCode);
                // FIXME: which formula is correct? both displayed in UI
                data.displayTotal = data.calculatedTotal;
                return data;
            });
        }

        function roundCurrency(val) {
            return Math.round((val || 0) * 100) / 100;
        }
    }
})();
