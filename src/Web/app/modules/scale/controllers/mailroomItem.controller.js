(function () {
  'use strict';
  angular.module('apexApp').controller('MailroomItemController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'MailroomItem';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/mailroomItem').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();