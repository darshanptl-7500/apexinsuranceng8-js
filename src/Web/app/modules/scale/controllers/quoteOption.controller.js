(function () {
  'use strict';
  angular.module('apexApp').controller('QuoteOptionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'QuoteOption';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/quoteOption').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();