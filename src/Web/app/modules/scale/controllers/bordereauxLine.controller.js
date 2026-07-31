(function () {
  'use strict';
  angular.module('apexApp').controller('BordereauxLineController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BordereauxLine';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/bordereauxLine').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();