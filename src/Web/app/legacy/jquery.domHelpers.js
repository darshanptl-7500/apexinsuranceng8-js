'use strict';

/**
 * Legacy jQuery DOM manipulation helpers - TECHNICAL DEBT
 * FIXME(2018-07): Replace with Angular directives/components
 */
var ACIP_DOM = (function ($) {

  return {
    highlightRow: function (selector, duration) {
      var $row = $(selector);
      $row.addClass('acip-row-highlight');
      setTimeout(function () {
        $row.removeClass('acip-row-highlight');
      }, duration || 2000);
    },

    scrollToElement: function (selector, offset) {
      var $el = $(selector);
      if ($el.length) {
        $('html, body').animate({
          scrollTop: $el.offset().top - (offset || 80)
        }, 300);
      }
    },

    toggleSidebar: function () {
      $('.acip-sidebar').toggleClass('collapsed');
      $('.acip-main-content').toggleClass('sidebar-collapsed');
      // Persist sidebar collapsed state - TODO(2019-04): Use Angular service
      try {
        localStorage.setItem('acip_sidebar_collapsed', $('.acip-sidebar').hasClass('collapsed') ? '1' : '0');
      } catch (e) { /* IE private mode */ }
    },

    initDataTable: function (selector, options) {
      // Placeholder for legacy DataTables integration
      var $table = $(selector);
      if ($table.length) {
        $table.addClass('table table-striped table-hover acip-data-table');
        ACIP_GLOBAL.log('info', 'DataTable initialized (stub): ' + selector);
      }
    },

    showModal: function (modalId) {
      $('#' + modalId).modal('show');
    },

    hideModal: function (modalId) {
      $('#' + modalId).modal('hide');
    },

    bindEnterKey: function (selector, callback) {
      $(selector).on('keypress', function (e) {
        if (e.which === 13) {
          callback(e);
        }
      });
    },

    setPageTitle: function (title) {
      document.title = title + ' | Apex Commercial Insurance Platform';
    }
  };
})(jQuery);
