(function () {
  'use strict';
  angular.module('apexApp').controller('CatastropheCodeController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CatastropheCode';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/catastropheCode').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();