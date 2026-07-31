'use strict';

angular.module('apexApp')
  .factory('httpInterceptor', ['$q', '$injector', 'ACIP_SESSION', 'ACIP_EVENTS', 'APP_CONSTANTS',
    function ($q, $injector, ACIP_SESSION, ACIP_EVENTS, APP_CONSTANTS) {

      var pendingRequests = 0;
      var apiHost = (APP_CONSTANTS && APP_CONSTANTS.apiHost) || 'http://localhost:8080';

      return {
        request: function (config) {
          pendingRequests++;

          // Grunt serve (9000) has no API — rewrite relative /api calls to IIS Express
          if (config.url && config.url.indexOf('/api') === 0) {
            config.url = apiHost + config.url;
          }

          var token = null;
          try {
            var SessionService = $injector.get('SessionService');
            token = SessionService.getToken();
          } catch (e) { /* SessionService not yet available */ }

          if (token) {
            config.headers = config.headers || {};
            config.headers.Authorization = 'Bearer ' + token;
          }

          // Add correlation ID for distributed tracing
          config.headers = config.headers || {};
          if (!config.headers['X-Correlation-Id']) {
            config.headers['X-Correlation-Id'] = 'acip-' + Date.now() + '-' + Math.random().toString(36).substr(2, 9);
          }

          return config;
        },

        requestError: function (rejection) {
          pendingRequests = Math.max(0, pendingRequests - 1);
          return $q.reject(rejection);
        },

        response: function (response) {
          pendingRequests = Math.max(0, pendingRequests - 1);
          return response;
        },

        responseError: function (rejection) {
          pendingRequests = Math.max(0, pendingRequests - 1);

          if (rejection.status === 401) {
            var $rootScope = $injector.get('$rootScope');
            $rootScope.$broadcast(ACIP_EVENTS.SESSION_EXPIRED);
          }

          if (rejection.status === 403) {
            var $rootScope403 = $injector.get('$rootScope');
            $rootScope403.$broadcast(ACIP_EVENTS.PERMISSION_DENIED, rejection.config.url);
          }

          // TODO(2021-07): Retry logic for 503 responses
          return $q.reject(rejection);
        }
      };
    }
  ]);
