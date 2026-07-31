(function () {
    'use strict';
    // NOTE (2017): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipMask', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipMask">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();