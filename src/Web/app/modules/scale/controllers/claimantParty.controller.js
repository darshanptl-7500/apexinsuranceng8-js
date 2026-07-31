(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimantPartyController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimantParty';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimantParty').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();