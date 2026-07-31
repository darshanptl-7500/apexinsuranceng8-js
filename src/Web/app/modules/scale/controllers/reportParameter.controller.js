(function () {
  'use strict';
  angular.module('apexApp').controller('ReportParameterController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReportParameter';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/reportParameter').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();