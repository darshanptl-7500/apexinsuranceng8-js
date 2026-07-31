'use strict';

angular.module('apexApp')
  .filter('policyStatus', function () {
    var statusMap = {
      'ACTIVE': { label: 'Active', cssClass: 'label-success' },
      'PENDING': { label: 'Pending', cssClass: 'label-warning' },
      'EXPIRED': { label: 'Expired', cssClass: 'label-default' },
      'CANCELLED': { label: 'Cancelled', cssClass: 'label-danger' },
      'SUSPENDED': { label: 'Suspended', cssClass: 'label-danger' },
      'RENEWAL': { label: 'Renewal Pending', cssClass: 'label-info' },
      'QUOTE': { label: 'Quote', cssClass: 'label-primary' }
    };

    return function (input, format) {
      var status = statusMap[input] || { label: input, cssClass: 'label-default' };
      if (format === 'class') {
        return status.cssClass;
      }
      return status.label;
    };
  });
