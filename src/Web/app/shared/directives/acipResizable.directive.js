(function () {
    'use strict';
    // HACK (2019): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipResizable', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipResizable">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();