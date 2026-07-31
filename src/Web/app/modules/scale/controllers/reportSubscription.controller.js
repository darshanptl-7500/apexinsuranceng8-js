(function () {
  'use strict';
  angular.module('apexApp').controller('ReportSubscriptionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReportSubscription';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/reportSubscription').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();