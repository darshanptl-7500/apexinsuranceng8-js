(function () {
  'use strict';
  angular.module('apexApp').controller('UiLayoutPresetController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'UiLayoutPreset';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/uiLayoutPreset').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();