'use strict';

/**
 * Legacy global helpers - TECHNICAL DEBT
 * TODO(2017-03): Eliminate global namespace pollution
 */
var ACIP_GLOBAL = (function () {
  var _config = {};

  return {
    init: function (config) {
      _config = config || {};
      window.ACIP_APP_VERSION = _config.appVersion || '1.0.0';
      window.ACIP_ENV = _config.environment || 'development';
    },

    getVersion: function () {
      return window.ACIP_APP_VERSION;
    },

    getEnvironment: function () {
      return window.ACIP_ENV;
    },

  // Legacy date formatter used across 40+ templates
    formatDate: function (date, format) {
      if (!date) { return ''; }
      return moment(date).format(format || 'MM/DD/YYYY');
    },

    formatCurrency: function (amount) {
      if (isNaN(amount)) { return '$0.00'; }
      return '$' + parseFloat(amount).toFixed(2).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
    },

    generateId: function (prefix) {
      return (prefix || 'ID') + '-' + Date.now().toString(36).toUpperCase();
    },

    log: function (level, message, data) {
      if (window.ACIP_ENV !== 'production') {
        console[level || 'log']('[ACIP] ' + message, data || '');
      }
    }
  };
})();
