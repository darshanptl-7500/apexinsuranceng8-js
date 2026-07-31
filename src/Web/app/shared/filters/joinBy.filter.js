(function () {
    'use strict';
    angular.module('apexApp').filter('joinBy', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();