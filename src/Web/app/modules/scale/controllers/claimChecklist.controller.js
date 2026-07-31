(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimChecklistController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimChecklist';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimChecklist').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();