(function () {
  'use strict';
  angular.module('apexApp').controller('QuoteSubjectivityController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'QuoteSubjectivity';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/quoteSubjectivity').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();