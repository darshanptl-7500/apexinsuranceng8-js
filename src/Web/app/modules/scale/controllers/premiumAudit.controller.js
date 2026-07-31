(function () {
  'use strict';
  angular.module('apexApp').controller('PremiumAuditController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PremiumAudit';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/premiumAudit').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();