(function () {
  'use strict';
  angular.module('apexApp').controller('BrokerPortalMessageController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BrokerPortalMessage';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/brokerPortalMessage').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();