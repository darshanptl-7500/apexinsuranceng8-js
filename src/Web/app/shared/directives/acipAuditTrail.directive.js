(function () {
    'use strict';
    // DEPRECATED (2022): use new service when UW rewrite lands
    angular.module('apexApp').directive('acipAuditTrail', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipAuditTrail">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();