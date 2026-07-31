(function () {
    'use strict';
    // DEPRECATED (2022): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipFilterBar', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipFilterBar">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();