(function () {
  'use strict';
  angular.module('apexApp').controller('ExposureUnitController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ExposureUnit';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/exposureUnit').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();