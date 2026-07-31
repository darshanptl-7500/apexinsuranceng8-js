'use strict';

/**
 * Legacy DI aliases — many scaffolded module controllers inject camelCase
 * apiService / sessionService while the app registers ApiService / SessionService.
 */
angular.module('apexApp')
  .factory('apiService', ['ApiService', function (ApiService) {
    return ApiService;
  }])
  .factory('sessionService', ['SessionService', function (SessionService) {
    return SessionService;
  }])
  .factory('authService', ['AuthService', function (AuthService) {
    return AuthService;
  }])
  .factory('globalSearchService', ['APP_CONSTANTS', 'ApiService', 'ACIP_API',
    function (APP_CONSTANTS, ApiService, ACIP_API) {
      var base = (APP_CONSTANTS && APP_CONSTANTS.apiBase) || (ACIP_API && ACIP_API.SEARCH_URL) || '/api/search';
      return {
        search: function (query, params) {
          var q = angular.extend({ q: query }, params || {});
          return ApiService.get(base, { params: q });
        },
        getAll: function (params) {
          return ApiService.get(base, { params: params || {} });
        }
      };
    }
  ]);
