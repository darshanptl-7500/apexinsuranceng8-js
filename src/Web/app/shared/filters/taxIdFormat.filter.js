(function () {
    'use strict';
    angular.module('apexApp').filter('taxIdFormat', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();