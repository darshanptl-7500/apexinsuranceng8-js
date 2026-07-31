(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimDiaryNoteController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimDiaryNote';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimDiaryNote').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();