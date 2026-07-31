'use strict';

angular.module('apexApp')
  .filter('yesNo', function () {
    return function (input, nullText) {
      if (input === null || input === undefined) {
        return nullText || 'N/A';
      }
      return input ? 'Yes' : 'No';
    };
  });
