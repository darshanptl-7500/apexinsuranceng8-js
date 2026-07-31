(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimPartyController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimParty';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimParty').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();