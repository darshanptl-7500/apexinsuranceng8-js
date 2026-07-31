(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyExclusionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyExclusion';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyExclusion').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();