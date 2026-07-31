(function () {
  'use strict';
  angular.module('apexApp').controller('ProductBundleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ProductBundle';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/productBundle').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();