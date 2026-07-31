(function () {
  'use strict';
  angular.module('apexApp').controller('ColumnPreferenceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ColumnPreference';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/columnPreference').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();