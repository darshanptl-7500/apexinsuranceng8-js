(function () {
    'use strict';
    // TODO (2023): refactor acipAddress when we have time
    angular.module('apexApp').directive('acipAddress', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipAddress">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();