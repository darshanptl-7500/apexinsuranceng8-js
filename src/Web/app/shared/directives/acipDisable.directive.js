(function () {
    'use strict';
    // FIXME (2023): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipDisable', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDisable">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();