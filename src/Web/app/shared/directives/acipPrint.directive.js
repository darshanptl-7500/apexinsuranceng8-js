(function () {
    'use strict';
    // DEPRECATED (2021): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipPrint', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPrint">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();