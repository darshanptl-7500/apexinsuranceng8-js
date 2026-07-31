(function () {
  'use strict';
  angular.module('apexApp').controller('TaxJurisdictionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'TaxJurisdiction';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/taxJurisdiction').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();