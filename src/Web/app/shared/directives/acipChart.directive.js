(function () {
    'use strict';
    // TODO (2021): refactor acipChart when we have time
    angular.module('apexApp').directive('acipChart', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipChart">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();