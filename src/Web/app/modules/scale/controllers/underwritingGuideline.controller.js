(function () {
  'use strict';
  angular.module('apexApp').controller('UnderwritingGuidelineController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'UnderwritingGuideline';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/underwritingGuideline').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();