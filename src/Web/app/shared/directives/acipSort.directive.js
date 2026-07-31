(function () {
    'use strict';
    // HACK (2018): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipSort', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipSort">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();