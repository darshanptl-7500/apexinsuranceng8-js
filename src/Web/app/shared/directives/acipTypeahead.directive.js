(function () {
    'use strict';
    // TODO (2019): refactor acipTypeahead when we have time
    angular.module('apexApp').directive('acipTypeahead', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipTypeahead">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();