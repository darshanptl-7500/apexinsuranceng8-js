(function () {
  'use strict';
  angular.module('apexApp').controller('TreatyAttachmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'TreatyAttachment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/treatyAttachment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();