(function () {
    'use strict';
    // DEPRECATED (2017): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipComment', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipComment">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();