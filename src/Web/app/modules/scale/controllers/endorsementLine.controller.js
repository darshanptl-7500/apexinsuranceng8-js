(function () {
  'use strict';
  angular.module('apexApp').controller('EndorsementLineController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'EndorsementLine';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/endorsementLine').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();