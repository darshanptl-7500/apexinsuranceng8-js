(function () {
  'use strict';
  angular.module('apexApp').controller('DocumentRetentionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'DocumentRetention';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/documentRetention').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();