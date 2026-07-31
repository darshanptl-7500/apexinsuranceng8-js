(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimNoteController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimNote';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimNote').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();