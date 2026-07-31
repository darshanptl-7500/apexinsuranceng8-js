(function () {
    'use strict';
    // NOTE (2016): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipPercent', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPercent">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();