(function () {
  'use strict';
  angular.module('apexApp').controller('EmailTemplateVersionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'EmailTemplateVersion';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/emailTemplateVersion').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();