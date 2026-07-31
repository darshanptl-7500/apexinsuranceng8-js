(function () {
  'use strict';
  angular.module('apexApp').service('UnderwritingGuidelineService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/underwritingGuideline', { params: p }); };
    this.get = function (id) { return $http.get('/api/underwritingGuideline/' + id); };
  }]);
})();