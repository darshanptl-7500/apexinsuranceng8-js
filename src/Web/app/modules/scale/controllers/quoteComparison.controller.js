(function () {
  'use strict';
  angular.module('apexApp').controller('QuoteComparisonController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'QuoteComparison';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/quoteComparison').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();