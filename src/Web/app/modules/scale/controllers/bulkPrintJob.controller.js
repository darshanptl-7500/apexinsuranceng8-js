(function () {
  'use strict';
  angular.module('apexApp').controller('BulkPrintJobController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BulkPrintJob';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/bulkPrintJob').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();