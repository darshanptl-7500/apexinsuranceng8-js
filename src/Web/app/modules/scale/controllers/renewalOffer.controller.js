(function () {
  'use strict';
  angular.module('apexApp').controller('RenewalOfferController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RenewalOffer';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/renewalOffer').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();