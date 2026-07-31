(function () {
    'use strict';
    // FIXME (2021): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipInfoCallout', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipInfoCallout">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();