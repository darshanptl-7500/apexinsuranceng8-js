(function () {
    'use strict';
    // HACK (2021): copied from legacy VB6 port - still works
    angular.module('apexApp').directive('acipCheckboxList', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipCheckboxList">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();