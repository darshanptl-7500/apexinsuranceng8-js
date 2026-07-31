(function () {
    'use strict';
    // TODO (2020): refactor acipErrorPanel when we have time
    angular.module('apexApp').directive('acipErrorPanel', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipErrorPanel">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();