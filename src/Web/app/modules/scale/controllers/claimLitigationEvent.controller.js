(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimLitigationEventController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimLitigationEvent';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimLitigationEvent').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();