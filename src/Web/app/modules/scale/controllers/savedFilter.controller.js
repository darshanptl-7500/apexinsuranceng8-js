(function () {
  'use strict';
  angular.module('apexApp').controller('SavedFilterController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SavedFilter';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/savedFilter').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();