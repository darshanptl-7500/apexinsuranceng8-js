(function () {
    'use strict';
    // TODO (2018): refactor acipAssign when we have time
    angular.module('apexApp').directive('acipAssign', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipAssign">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();