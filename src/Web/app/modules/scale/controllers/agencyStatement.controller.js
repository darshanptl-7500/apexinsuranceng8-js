(function () {
  'use strict';
  angular.module('apexApp').controller('AgencyStatementController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AgencyStatement';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/agencyStatement').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();