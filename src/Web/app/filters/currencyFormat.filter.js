'use strict';

angular.module('apexApp')
  .filter('currencyFormat', function () {
    return function (input, symbol) {
      if (input === null || input === undefined || isNaN(input)) {
        return (symbol || '$') + '0.00';
      }
      var num = parseFloat(input);
      var formatted = Math.abs(num).toFixed(2).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
      var prefix = symbol || '$';
      return (num < 0 ? '-' : '') + prefix + formatted;
    };
  });
