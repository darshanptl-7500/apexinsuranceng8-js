(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('complianceChecklistLegacyService', function () {
        return { noop: function () { return null; } };
    });
})();