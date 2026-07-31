(function () {
    'use strict';
    angular.module('apexApp').filter('truncateMiddle', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();