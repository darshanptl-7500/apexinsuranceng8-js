(function () {
    'use strict';
    // DEPRECATED (2019): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipPolicyNumber', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPolicyNumber">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();