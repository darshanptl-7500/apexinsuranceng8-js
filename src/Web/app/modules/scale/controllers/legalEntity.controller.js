(function () {
  'use strict';
  angular.module('apexApp').controller('LegalEntityController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'LegalEntity';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/legalEntity').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();