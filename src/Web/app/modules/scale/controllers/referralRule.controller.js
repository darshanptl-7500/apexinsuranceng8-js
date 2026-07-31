(function () {
  'use strict';
  angular.module('apexApp').controller('ReferralRuleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReferralRule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/referralRule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();