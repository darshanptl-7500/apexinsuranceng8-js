(function () {
    'use strict';
    // HACK (2020): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipPriority', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPriority">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();