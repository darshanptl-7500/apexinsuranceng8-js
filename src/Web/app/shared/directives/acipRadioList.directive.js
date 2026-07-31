(function () {
    'use strict';
    // NOTE (2022): business asked for this overnight - revisit
    angular.module('apexApp').directive('acipRadioList', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipRadioList">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();