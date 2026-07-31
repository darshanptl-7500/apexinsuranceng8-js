'use strict';

angular.module('apexApp')
  .provider('featureFlag', ['ACIP_FEATURE_FLAGS', function (ACIP_FEATURE_FLAGS) {

    var flags = angular.copy(ACIP_FEATURE_FLAGS);
    var overrides = {};

    this.setFlag = function (name, value) {
      overrides[name] = value;
    };

    this.$get = function () {
      return {
        isEnabled: function (flagName) {
          if (overrides.hasOwnProperty(flagName)) {
            return !!overrides[flagName];
          }
          return !!flags[flagName];
        },

        getAll: function () {
          return angular.extend({}, flags, overrides);
        },

        setOverride: function (flagName, value) {
          // FIXME(2019-12): Overrides are not persisted - dev convenience only
          overrides[flagName] = value;
        },

        clearOverrides: function () {
          overrides = {};
        }
      };
    };
  }]);
