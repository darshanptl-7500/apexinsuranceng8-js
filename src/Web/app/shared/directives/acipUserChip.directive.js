(function () {
    'use strict';
    // TODO (2018): refactor acipUserChip when we have time
    angular.module('apexApp').directive('acipUserChip', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipUserChip">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();