(function () {
    'use strict';
    // TODO (2023): refactor acipColumnPicker when we have time
    angular.module('apexApp').directive('acipColumnPicker', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipColumnPicker">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();