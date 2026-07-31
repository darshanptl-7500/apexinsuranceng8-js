(function () {
    'use strict';
    // HACK (2017): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipBreadcrumb', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipBreadcrumb">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();