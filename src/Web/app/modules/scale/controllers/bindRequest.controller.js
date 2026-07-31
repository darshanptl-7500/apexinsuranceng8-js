(function () {
  'use strict';
  angular.module('apexApp').controller('BindRequestController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BindRequest';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/bindRequest').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();