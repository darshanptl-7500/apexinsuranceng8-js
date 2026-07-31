(function () {
    'use strict';
    // TODO (2021): refactor acipUpload when we have time
    angular.module('apexApp').directive('acipUpload', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipUpload">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();