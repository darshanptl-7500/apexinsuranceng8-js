(function () {
  'use strict';
  angular.module('apexApp').controller('ReportDefinitionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReportDefinition';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/reportDefinition').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();