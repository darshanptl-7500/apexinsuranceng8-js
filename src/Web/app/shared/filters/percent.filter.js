(function () {
    'use strict';
    angular.module('apexApp').filter('percent', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();