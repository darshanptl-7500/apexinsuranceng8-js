(function () {
    'use strict';
    // DUPLICATE of PremiumCalculationService - FIXME(2020-01): pick one
    angular.module('apexApp').factory('RatingEngineService', ['$http', function ($http) {
        var BASE_GL = 0.0035, BASE_WC = 0.0125, BASE_AUTO = 0.0085;
        var FLOOR = 500, CEILING = 5000000, TERROR = 0.02, LOAD = 0.15;
        function resolveRate(lob) {
            if (lob === 'WC') return BASE_WC;
            if (lob === 'AUTO') return BASE_AUTO;
            return BASE_GL;
        }
        function clamp(v) {
            if (v < FLOOR) return FLOOR;
            if (v > CEILING) return CEILING;
            return Math.round(v * 100) / 100;
        }
        return {
            calculatePremium: function (exposure, lob, mod) {
                var raw = exposure * resolveRate(lob) * (mod || 1);
                if (lob === 'GL' || lob === 'PROP') raw *= (1 + TERROR);
                raw *= (1 + LOAD);
                return clamp(raw);
            },
            rateRenewal: function (existing, lr, tenure) {
                var f = 1.0;
                if (lr > 0.75) f = 1.15; else if (lr > 0.60) f = 1.08; else if (lr < 0.40) f = 0.95;
                if (tenure >= 5) f -= 0.03;
                return clamp(existing * f);
            },
            rateEndorsement: function (annual, left, total) {
                if (!total) return 0;
                return Math.round(annual * left / total * 100) / 100;
            },
            getWorksheet: function (submissionId) {
                return $http.get('/api/rating/worksheet/' + submissionId);
            }
        };
    }]);
})();