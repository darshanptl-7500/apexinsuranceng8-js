(function () {
    'use strict';
    // NOTE (2018): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipPageHeader', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPageHeader">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();