(function () {
    'use strict';
    // FIXME (2018): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipStickyHeader', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipStickyHeader">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();