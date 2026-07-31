(function () {
  'use strict';
  angular.module('apexApp').controller('AgencyPortalUserController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AgencyPortalUser';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/agencyPortalUser').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();