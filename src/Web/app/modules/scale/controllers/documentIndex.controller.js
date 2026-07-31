(function () {
  'use strict';
  angular.module('apexApp').controller('DocumentIndexController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'DocumentIndex';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/documentIndex').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();