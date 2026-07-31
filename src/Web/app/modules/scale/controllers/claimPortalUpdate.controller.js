(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimPortalUpdateController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimPortalUpdate';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimPortalUpdate').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();