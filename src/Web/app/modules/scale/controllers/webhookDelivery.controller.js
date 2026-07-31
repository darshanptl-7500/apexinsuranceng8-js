(function () {
  'use strict';
  angular.module('apexApp').controller('WebhookDeliveryController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WebhookDelivery';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/webhookDelivery').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();