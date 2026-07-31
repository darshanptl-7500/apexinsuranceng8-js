(function () {
  'use strict';
  angular.module('apexApp').controller('VendorInvoiceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'VendorInvoice';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/vendorInvoice').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();