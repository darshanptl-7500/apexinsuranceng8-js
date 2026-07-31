(function () {
  'use strict';
  angular.module('apexApp').controller('ProducerLicenseController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ProducerLicense';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/producerLicense').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();