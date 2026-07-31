(function () {
    'use strict';
    // TODO (2017): refactor acipTabset when we have time
    angular.module('apexApp').directive('acipTabset', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipTabset">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();