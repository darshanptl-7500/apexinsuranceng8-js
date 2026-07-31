(function () {
    'use strict';
    // NOTE (2020): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipClipboard', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipClipboard">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();