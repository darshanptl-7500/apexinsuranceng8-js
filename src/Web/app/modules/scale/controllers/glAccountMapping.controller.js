(function () {
  'use strict';
  angular.module('apexApp').controller('GlAccountMappingController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'GlAccountMapping';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/glAccountMapping').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();