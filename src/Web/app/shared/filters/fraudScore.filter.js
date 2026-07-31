(function () {
    'use strict';
    angular.module('apexApp').filter('fraudScore', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();