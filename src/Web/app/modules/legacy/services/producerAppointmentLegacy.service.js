(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('producerAppointmentLegacyService', function () {
        return { noop: function () { return null; } };
    });
})();