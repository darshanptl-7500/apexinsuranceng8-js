(function () {
  'use strict';
  angular.module('apexApp').controller('UserPreferenceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'UserPreference';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/userPreference').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();