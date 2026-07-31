(function () {
  'use strict';
  angular.module('apexApp').service('InvoiceReminderService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/invoiceReminder', { params: p }); };
    this.get = function (id) { return $http.get('/api/invoiceReminder/' + id); };
  }]);
})();