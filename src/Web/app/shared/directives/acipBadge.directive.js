(function () {
    'use strict';
    // FIXME (2022): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipBadge', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipBadge">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();