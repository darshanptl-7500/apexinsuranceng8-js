(function () {
  'use strict';
  angular.module('apexApp').controller('WorkQueueDefinitionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WorkQueueDefinition';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/workQueueDefinition').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();