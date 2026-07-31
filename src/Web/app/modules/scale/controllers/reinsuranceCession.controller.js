(function () {
  'use strict';
  angular.module('apexApp').controller('ReinsuranceCessionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReinsuranceCession';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/reinsuranceCession').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();