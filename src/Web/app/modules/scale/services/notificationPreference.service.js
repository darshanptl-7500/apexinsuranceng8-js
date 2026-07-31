(function () {
  'use strict';
  angular.module('apexApp').service('NotificationPreferenceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/notificationPreference', { params: p }); };
    this.get = function (id) { return $http.get('/api/notificationPreference/' + id); };
  }]);
})();