(function () {
  'use strict';
  angular.module('apexApp').controller('NaicsMappingController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'NaicsMapping';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/naicsMapping').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();