(function () {
    'use strict';
    // DEPRECATED (2020): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipThumbnail', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipThumbnail">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();