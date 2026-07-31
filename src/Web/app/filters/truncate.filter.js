'use strict';

angular.module('apexApp')
  .filter('truncate', function () {
    return function (input, length, suffix) {
      if (!input) { return ''; }
      length = length || 50;
      suffix = suffix || '...';
      if (input.length <= length) {
        return input;
      }
      return input.substring(0, length) + suffix;
    };
  });
