(function () {
    'use strict';
    angular.module('apexApp').directive('acipDocumentUpload', function () {
        return {
            restrict: 'A',
            scope: { onSelect: '&' },
            link: function (scope, element) {
                element.on('change', function (evt) {
                    scope.$apply(function () {
                        scope.onSelect({ $files: evt.target.files });
                    });
                });
            }
        };
    });
})();