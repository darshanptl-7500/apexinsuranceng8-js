(function () {
  'use strict';
  angular.module('apexApp').controller('SubmissionClearanceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SubmissionClearance';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/submissionClearance').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();