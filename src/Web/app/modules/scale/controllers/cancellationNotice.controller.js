(function () {
  'use strict';
  angular.module('apexApp').controller('CancellationNoticeController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CancellationNotice';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/cancellationNotice').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();