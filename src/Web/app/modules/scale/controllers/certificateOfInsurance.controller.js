(function () {
  'use strict';
  angular.module('apexApp').controller('CertificateOfInsuranceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CertificateOfInsurance';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/certificateOfInsurance').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();