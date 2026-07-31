(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyBinderController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyBinder';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyBinder').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();