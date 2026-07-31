'use strict';

angular.module('apexApp')
  .directive('acipLoading', function () {
    return {
      restrict: 'A',
      link: function (scope, element, attrs) {
        scope.$watch(attrs.acipLoading, function (isLoading) {
          if (isLoading) {
            element.removeClass('ng-hide').addClass('acip-loading-active');
          } else {
            element.addClass('ng-hide').removeClass('acip-loading-active');
          }
        });
      }
    };
  });
