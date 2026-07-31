(function () {
    'use strict';
    // TODO (2019): refactor acipTrim when we have time
    angular.module('apexApp').directive('acipTrim', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipTrim">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();