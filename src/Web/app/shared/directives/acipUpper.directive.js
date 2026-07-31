(function () {
    'use strict';
    // DEPRECATED (2018): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipUpper', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipUpper">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();