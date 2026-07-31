(function () {
  'use strict';
  angular.module('apexApp').controller('DataExportJobController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'DataExportJob';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/dataExportJob').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();