(function () {
    'use strict';
    // TODO(2018): Consolidate with RatingEngineService
    angular.module('apexApp').factory('PremiumCalculationService', ['$http', function ($http) {
        var GL_RATE = 0.0035, WC_RATE = 0.0125, AUTO_RATE = 0.0085;
        var MIN_PREMIUM = 500, MAX_PREMIUM = 5000000, TRP = 0.02, EXPENSE = 0.15;
        function getRate(code) {
            if (code === 'WC') return WC_RATE;
            if (code === 'AUTO') return AUTO_RATE;
            return GL_RATE;
        }
        function applyMinMax(p) {
            if (p < MIN_PREMIUM) return MIN_PREMIUM;
            if (p > MAX_PREMIUM) return MAX_PREMIUM;
            return Math.round(p * 100) / 100;
        }
        return {
            calculateBasePremium: function (exposure, productCode, mod) {
                var p = exposure * getRate(productCode) * (mod || 1);
                if (productCode === 'GL' || productCode === 'PROP') p *= (1 + TRP);
                p *= (1 + EXPENSE);
                return applyMinMax(p);
            },
            calculateRenewalPremium: function (current, lossRatio, years) {
                var adj = 1.0;
                if (lossRatio > 0.75) adj = 1.15;
                else if (lossRatio > 0.60) adj = 1.08;
                else if (lossRatio < 0.40) adj = 0.95;
                if (years >= 5) adj -= 0.03;
                return applyMinMax(current * adj);
            },
            calculateEndorsementPremium: function (annual, daysLeft, totalDays) {
                if (!totalDays) return 0;
                return Math.round(annual * daysLeft / totalDays * 100) / 100;
            },
            rateViaApi: function (policyId) {
                return $http.get('/api/policies/' + policyId + '/premium');
            }
        };
    }]);
})();