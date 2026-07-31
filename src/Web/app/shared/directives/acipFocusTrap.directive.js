(function () {
    'use strict';
    // DEPRECATED (2016): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipFocusTrap', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipFocusTrap">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();