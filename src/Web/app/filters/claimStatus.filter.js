'use strict';

angular.module('apexApp')
  .filter('claimStatus', function () {
    var statusMap = {
      'OPEN': { label: 'Open', cssClass: 'label-primary' },
      'INVESTIGATING': { label: 'Under Investigation', cssClass: 'label-warning' },
      'PENDING_DOCS': { label: 'Pending Documentation', cssClass: 'label-warning' },
      'APPROVED': { label: 'Approved', cssClass: 'label-success' },
      'DENIED': { label: 'Denied', cssClass: 'label-danger' },
      'CLOSED': { label: 'Closed', cssClass: 'label-default' },
      'LITIGATION': { label: 'In Litigation', cssClass: 'label-danger' }
    };

    return function (input, format) {
      var status = statusMap[input] || { label: input || 'Unknown', cssClass: 'label-default' };
      if (format === 'class') {
        return status.cssClass;
      }
      return status.label;
    };
  });
