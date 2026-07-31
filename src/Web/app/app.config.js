'use strict';

angular.module('apexApp')
  .config([
    '$httpProvider',
    '$translateProvider',
    '$locationProvider',
    '$urlRouterProvider',
    'ACIP_API',
    function ($httpProvider, $translateProvider, $locationProvider, $urlRouterProvider, ACIP_API) {

      // Enable HTML5 mode - TODO(2019-08): Coordinate with IIS URL rewrite rules
      $locationProvider.html5Mode({
        enabled: false,
        requireBase: false
      });

      $urlRouterProvider.otherwise('/auth/login');

      // HTTP interceptors
      $httpProvider.interceptors.push('httpInterceptor');

      // Default headers
      $httpProvider.defaults.headers.common['X-Requested-With'] = 'XMLHttpRequest';
      $httpProvider.defaults.headers.common['X-ACIP-Client'] = 'web-spa';
      $httpProvider.defaults.headers.common['X-ACIP-Version'] = '1.0.0';

      // i18n configuration
      $translateProvider.useStaticFilesLoader({
        prefix: 'i18n/',
        suffix: '.json'
      });

      $translateProvider.preferredLanguage('en-US');
      $translateProvider.fallbackLanguage('en-US');
      $translateProvider.useSanitizeValueStrategy('sanitizeParameters');

      // FIXME(2017-11): Hardcoded missing translation handler - should log to server
      $translateProvider.useMissingTranslationHandlerLog();
    }
  ]);
