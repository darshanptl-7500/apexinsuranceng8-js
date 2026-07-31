(function () {
  'use strict';
  angular.module('apexApp').controller('WorkbookSnapshotController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WorkbookSnapshot';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/workbookSnapshot').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();