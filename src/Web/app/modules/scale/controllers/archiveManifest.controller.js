(function () {
  'use strict';
  angular.module('apexApp').controller('ArchiveManifestController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ArchiveManifest';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/archiveManifest').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();