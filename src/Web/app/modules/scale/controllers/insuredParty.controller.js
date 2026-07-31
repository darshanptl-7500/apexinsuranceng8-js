(function () {
  'use strict';
  angular.module('apexApp').controller('InsuredPartyController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'InsuredParty';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/insuredParty').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();