(function () {
    'use strict';
    // FIXME (2016): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipSavedView', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipSavedView">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();