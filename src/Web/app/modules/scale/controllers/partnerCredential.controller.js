(function () {
  'use strict';
  angular.module('apexApp').controller('PartnerCredentialController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PartnerCredential';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/partnerCredential').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();