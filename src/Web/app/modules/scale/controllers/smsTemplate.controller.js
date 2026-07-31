(function () {
  'use strict';
  angular.module('apexApp').controller('SmsTemplateController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SmsTemplate';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/smsTemplate').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();