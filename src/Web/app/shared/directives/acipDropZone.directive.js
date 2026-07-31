(function () {
    'use strict';
    // DEPRECATED (2021): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipDropZone', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDropZone">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();