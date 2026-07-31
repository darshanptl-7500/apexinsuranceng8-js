(function () {
    'use strict';
    // FIXME (2023): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipQr', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipQr">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();