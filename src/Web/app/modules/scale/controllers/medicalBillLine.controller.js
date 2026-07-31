(function () {
  'use strict';
  angular.module('apexApp').controller('MedicalBillLineController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'MedicalBillLine';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/medicalBillLine').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();