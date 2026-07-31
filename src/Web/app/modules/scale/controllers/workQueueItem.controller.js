(function () {
  'use strict';
  angular.module('apexApp').controller('WorkQueueItemController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WorkQueueItem';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/workQueueItem').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();