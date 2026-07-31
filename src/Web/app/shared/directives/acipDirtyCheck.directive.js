(function () {
    'use strict';
    // TODO (2022): refactor acipDirtyCheck when we have time
    angular.module('apexApp').directive('acipDirtyCheck', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDirtyCheck">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();