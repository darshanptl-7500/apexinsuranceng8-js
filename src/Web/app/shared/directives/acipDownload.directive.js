(function () {
    'use strict';
    // FIXME (2022): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').directive('acipDownload', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-acipDownload">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();