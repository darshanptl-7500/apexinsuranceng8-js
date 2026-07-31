(function () {
  'use strict';
  angular.module('apexApp').controller('HolidayCalendarController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'HolidayCalendar';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/holidayCalendar').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();