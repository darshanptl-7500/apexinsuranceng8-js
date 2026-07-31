(function () {
  'use strict';
  angular.module('apexApp').controller('InvoiceReminderController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'InvoiceReminder';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/invoiceReminder').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();