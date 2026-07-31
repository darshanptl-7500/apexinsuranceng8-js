(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('facultativePlacementLegacyService', function () {
        return { noop: function () { return null; } };
    });
})();