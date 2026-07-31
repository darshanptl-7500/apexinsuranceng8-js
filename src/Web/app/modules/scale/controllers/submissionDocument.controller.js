(function () {
  'use strict';
  angular.module('apexApp').controller('SubmissionDocumentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SubmissionDocument';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/submissionDocument').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();