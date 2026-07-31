(function () {
  'use strict';
  angular.module('apexApp').service('ManualRateOverrideService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/manualRateOverride', { params: p }); };
    this.get = function (id) { return $http.get('/api/manualRateOverride/' + id); };
  }]);
})();