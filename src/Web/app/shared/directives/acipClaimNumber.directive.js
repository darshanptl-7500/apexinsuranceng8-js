(function () {
    'use strict';
    // TODO (2020): refactor acipClaimNumber when we have time
    angular.module('apexApp').directive('acipClaimNumber', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipClaimNumber">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();