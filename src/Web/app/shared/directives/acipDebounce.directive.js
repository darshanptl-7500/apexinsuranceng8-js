(function () {
    'use strict';
    // FIXME (2020): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipDebounce', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDebounce">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();