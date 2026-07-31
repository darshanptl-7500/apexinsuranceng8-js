(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('paymentPortalLegacyService', function () {
        return { noop: function () { return null; } };
    });
})();