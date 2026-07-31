'use strict';

/**
 * Focused Karma config for Unified Workbench Jasmine specs.
 * Full suite: karma.conf.js / `npm test`
 */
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
      'bower_components/angular-cookies/angular-cookies.js',
      'bower_components/angular-sanitize/angular-sanitize.js',
      'bower_components/lodash/lodash.js',
      'bower_components/moment/moment.js',
      'test/helpers/test-helpers.js',
      'app/workbench/workbench.module.js',
      'app/workbench/services/**/*.js',
      'app/workbench/controllers/**/*.js',
      'test/spec/workbench/**/*.spec.js'
    ],
    exclude: [],
    reporters: ['progress'],
    port: 9877,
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
