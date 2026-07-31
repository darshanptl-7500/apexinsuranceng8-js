(function () {
  'use strict';
  angular.module('apexApp').controller('SubmissionNoteController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SubmissionNote';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/submissionNote').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();