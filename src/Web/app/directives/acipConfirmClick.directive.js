'use strict';

angular.module('apexApp')
  .directive('acipConfirmClick', ['$window', function ($window) {
    return {
      restrict: 'A',
      priority: 1,
      link: function (scope, element, attrs) {
        element.on('click', function (event) {
          var message = attrs.acipConfirmClick || 'Are you sure?';
          if (!$window.confirm(message)) {
            event.preventDefault();
            event.stopImmediatePropagation();
          }
        });
      }
    };
  }]);
