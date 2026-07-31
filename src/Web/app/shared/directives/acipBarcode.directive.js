(function () {
    'use strict';
    // TODO (2022): refactor acipBarcode when we have time
    angular.module('apexApp').directive('acipBarcode', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipBarcode">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();