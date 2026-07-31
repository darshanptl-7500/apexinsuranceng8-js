(function () {
  'use strict';
  angular.module('apexApp').controller('UwNoteController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'UwNote';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/uwNote').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();