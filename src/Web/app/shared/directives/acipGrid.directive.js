(function () {
    'use strict';
    // TODO (2016): refactor acipGrid when we have time
    angular.module('apexApp').directive('acipGrid', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipGrid">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();