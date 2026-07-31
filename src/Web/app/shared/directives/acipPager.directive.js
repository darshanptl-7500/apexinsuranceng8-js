(function () {
    'use strict';
    // FIXME (2017): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipPager', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipPager">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();