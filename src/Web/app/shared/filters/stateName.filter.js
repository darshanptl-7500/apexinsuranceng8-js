(function () {
    'use strict';
    angular.module('apexApp').filter('stateName', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();