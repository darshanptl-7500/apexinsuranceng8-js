(function () {
    'use strict';
    // NOTE (2023): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipKeyboard', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipKeyboard">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();