(function () {
  'use strict';
  angular.module('apexApp').service('RiskSurveyService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/riskSurvey', { params: p }); };
    this.get = function (id) { return $http.get('/api/riskSurvey/' + id); };
  }]);
})();