(function () {
  'use strict';
  angular.module('apexApp').controller('RiskSurveyController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RiskSurvey';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/riskSurvey').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();