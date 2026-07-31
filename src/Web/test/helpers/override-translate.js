'use strict';

/**
 * Karma bootstrap: replace async i18n file loader with an in-memory stub
 * so module('apexApp') specs do not require i18n/*.json over $httpBackend.
 * Loaded after app.config.js so this config overrides useStaticFilesLoader.
 */
angular.module('apexApp')
  .factory('acipTestTranslateLoader', ['$q', function ($q) {
    return function () {
      return $q.when({});
    };
  }])
  .config(['$translateProvider', function ($translateProvider) {
    $translateProvider.translations('en-US', {});
    $translateProvider.preferredLanguage('en-US');
    $translateProvider.fallbackLanguage('en-US');
    $translateProvider.useLoader('acipTestTranslateLoader');
  }]);
