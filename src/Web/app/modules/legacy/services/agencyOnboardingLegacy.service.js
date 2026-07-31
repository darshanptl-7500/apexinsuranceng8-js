(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('agencyOnboardingLegacyService', function () {
        return { noop: function () { return null; } };
    });
})();