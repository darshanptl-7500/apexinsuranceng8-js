(function () {
    'use strict';
    // HACK (2023): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipVersion', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipVersion">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();