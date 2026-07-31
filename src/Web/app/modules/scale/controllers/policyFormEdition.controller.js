(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyFormEditionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyFormEdition';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyFormEdition').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();