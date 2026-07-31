(function () {
  'use strict';
  angular.module('apexApp').controller('EndorsementBatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'EndorsementBatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/endorsementBatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();