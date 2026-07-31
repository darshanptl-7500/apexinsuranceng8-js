(function () {
    'use strict';
    // DEPRECATED (2023): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipToggle', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipToggle">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();