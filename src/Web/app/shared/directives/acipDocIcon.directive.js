(function () {
    'use strict';
    // NOTE (2019): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipDocIcon', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDocIcon">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();