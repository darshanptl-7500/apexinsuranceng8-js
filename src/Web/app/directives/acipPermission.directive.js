'use strict';

angular.module('apexApp')
  .directive('acipPermission', ['AuthService', function (AuthService) {
    return {
      restrict: 'A',
      link: function (scope, element, attrs) {
        function checkPermission() {
          var permission = attrs.acipPermission;
          if (!AuthService.hasPermission(permission)) {
            element.addClass('ng-hide');
            element.attr('aria-hidden', 'true');
          } else {
            element.removeClass('ng-hide');
            element.removeAttr('aria-hidden');
          }
        }

        checkPermission();
        scope.$on('acip:user:loggedIn', checkPermission);
        scope.$on('acip:user:loggedOut', checkPermission);
        attrs.$observe('acipPermission', checkPermission);
      }
    };
  }]);
