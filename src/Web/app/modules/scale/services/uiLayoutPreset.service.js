(function () {
  'use strict';
  angular.module('apexApp').service('UiLayoutPresetService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/uiLayoutPreset', { params: p }); };
    this.get = function (id) { return $http.get('/api/uiLayoutPreset/' + id); };
  }]);
})();