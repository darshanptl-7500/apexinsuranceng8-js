(function () {
    'use strict';
    // TODO (2016): refactor acipProgress when we have time
    angular.module('apexApp').directive('acipProgress', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipProgress">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();