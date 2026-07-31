(function () {
    'use strict';
    angular.module('apexApp').filter('deductible', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();