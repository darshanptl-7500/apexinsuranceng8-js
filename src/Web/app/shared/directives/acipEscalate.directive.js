(function () {
    'use strict';
    // FIXME (2019): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipEscalate', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipEscalate">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();