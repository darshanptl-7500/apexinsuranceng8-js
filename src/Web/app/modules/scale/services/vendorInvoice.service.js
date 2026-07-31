(function () {
  'use strict';
  angular.module('apexApp').service('VendorInvoiceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/vendorInvoice', { params: p }); };
    this.get = function (id) { return $http.get('/api/vendorInvoice/' + id); };
  }]);
})();