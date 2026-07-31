(function () {
    'use strict';
    // TODO (2017): refactor acipInfiniteScroll when we have time
    angular.module('apexApp').directive('acipInfiniteScroll', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipInfiniteScroll">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();