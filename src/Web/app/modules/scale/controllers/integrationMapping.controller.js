(function () {
  'use strict';
  angular.module('apexApp').controller('IntegrationMappingController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'IntegrationMapping';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/integrationMapping').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();