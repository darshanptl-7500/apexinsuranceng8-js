(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimDocumentLinkController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimDocumentLink';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimDocumentLink').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();