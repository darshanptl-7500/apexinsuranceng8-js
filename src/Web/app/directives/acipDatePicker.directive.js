'use strict';

angular.module('apexApp')
  .directive('acipDatePicker', function () {
    return {
      restrict: 'A',
      require: 'ngModel',
      link: function (scope, element, attrs, ngModel) {
        // TODO(2018-01): Replace with proper datepicker widget (bootstrap-datepicker)
        element.attr('type', 'date');

        ngModel.$formatters.push(function (value) {
          if (!value) { return null; }
          return moment(value).format('YYYY-MM-DD');
        });

        ngModel.$parsers.push(function (value) {
          if (!value) { return null; }
          return moment(value).toDate();
        });

        element.on('change', function () {
          scope.$apply(function () {
            ngModel.$setViewValue(element.val());
          });
        });
      }
    };
  });
