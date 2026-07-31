(function () {
    'use strict';
    // HACK (2022): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipRiskScore', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipRiskScore">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();