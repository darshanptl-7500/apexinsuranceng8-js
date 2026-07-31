(function () {
  'use strict';
  angular.module('apexApp').controller('CertificateHolderController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CertificateHolder';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/certificateHolder').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();