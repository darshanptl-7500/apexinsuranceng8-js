(function () {
  'use strict';
  angular.module('apexApp').controller('FxConversionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'FxConversion';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/fxConversion').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();