(function () {
  'use strict';
  angular.module('apexApp').service('HolidayCalendarService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/holidayCalendar', { params: p }); };
    this.get = function (id) { return $http.get('/api/holidayCalendar/' + id); };
  }]);
})();