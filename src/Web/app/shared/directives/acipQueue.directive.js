(function () {
    'use strict';
    // NOTE (2021): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipQueue', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipQueue">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();