(function () {
  'use strict';
  angular.module('apexApp').controller('WebhookSubscriptionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WebhookSubscription';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/webhookSubscription').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();