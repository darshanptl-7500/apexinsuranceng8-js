(function () {
  'use strict';
  angular.module('apexApp').controller('AppetiteGuideController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AppetiteGuide';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/appetiteGuide').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();