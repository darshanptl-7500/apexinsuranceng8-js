'use strict';

module.exports = function (config) {
  config.set({
    basePath: '',
    frameworks: ['jasmine'],
    files: [
      'bower_components/jquery/dist/jquery.js',
      'bower_components/angular/angular.js',
      'bower_components/angular-mocks/angular-mocks.js',
      'bower_components/angular-animate/angular-animate.js',
      'bower_components/angular-messages/angular-messages.js',
      'bower_components/angular-ui-router/release/angular-ui-router.js',
      'bower_components/angular-translate/angular-translate.js',
      'bower_components/angular-translate-loader-static-files/angular-translate-loader-static-files.js',
      'bower_components/angular-cookies/angular-cookies.js',
      'bower_components/angular-sanitize/angular-sanitize.js',
      'bower_components/lodash/lodash.js',
      'bower_components/moment/moment.js',
      'test/helpers/test-helpers.js',
      'app/legacy/globalHelpers.js',
      'app/legacy/jquery.domHelpers.js',
      'app/app.module.js',
      'app/app.constants.js',
      'app/providers/**/*.js',
      'app/factories/**/*.js',
      'app/services/**/*.js',
      'app/filters/**/*.js',
      'app/directives/**/*.js',
      'app/controllers/**/*.js',
      'app/modules/**/*.js',
      'app/workbench/workbench.module.js',
      'app/workbench/services/**/*.js',
      'app/workbench/controllers/**/*.js',
      'app/app.config.js',
      'test/helpers/override-translate.js',
      'app/app.routes.js',
      'app/app.run.js',
      'test/spec/**/*.spec.js'
    ],
    exclude: [],
    preprocessors: {
      'views/**/*.html': ['ng-html2js']
    },
    ngHtml2JsPreprocessor: {
      moduleName: 'apexApp.templates',
      cacheIdFromPath: function (filepath) {
        return filepath.replace(/^views\//, '');
      }
    },
    reporters: ['progress'],
    port: 9876,
    colors: true,
    logLevel: config.LOG_INFO,
    autoWatch: false,
    browsers: ['ChromeHeadless'],
    customLaunchers: {
      ChromeHeadless: {
        base: 'Chrome',
        flags: ['--headless', '--disable-gpu', '--no-sandbox']
      }
    },
    singleRun: true,
    concurrency: Infinity
  });
};
