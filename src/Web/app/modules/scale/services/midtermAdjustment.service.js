(function () {
  'use strict';
  angular.module('apexApp').service('MidtermAdjustmentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/midtermAdjustment', { params: p }); };
    this.get = function (id) { return $http.get('/api/midtermAdjustment/' + id); };
  }]);
})();