(function () {
  'use strict';
  angular.module('apexApp').controller('BindAuthorityController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BindAuthority';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/bindAuthority').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();