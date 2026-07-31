(function () {
  'use strict';
  angular.module('apexApp').controller('QuotePortalLinkController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'QuotePortalLink';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/quotePortalLink').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();