(function () {
  'use strict';
  angular.module('apexApp').controller('NotificationPreferenceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'NotificationPreference';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/notificationPreference').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();