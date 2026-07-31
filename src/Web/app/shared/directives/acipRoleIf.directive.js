(function () {
    'use strict';
    // HACK (2016): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipRoleIf', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipRoleIf">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();