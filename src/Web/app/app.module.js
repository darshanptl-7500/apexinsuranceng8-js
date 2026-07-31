'use strict';

/**
 * Apex Commercial Insurance Platform
 * Main application module
 *
 * FIXME(2018-04): Module dependency list has grown unwieldy - consider lazy loading
 *
 * HYBRID (2024 POC): ~40% of product routes are hosted by Angular 8 components
 * downgraded via ngUpgrade (see ng8/ and data.hybrid === 'angular8' in app.routes.js).
 * Unmigrated domains (workbench, underwriting, workflow, policies deep, claims,
 * scale, legacy) remain AngularJS controllers / $scope / ui-router.
 */
angular.module('apexApp', [
  'ui.router',
  'ngAnimate',
  'ngMessages',
  'ngCookies',
  'ngSanitize',
  'pascalprecht.translate',
  'apexApp.auth',
  'apexApp.customers',
  'apexApp.brokers',
  'apexApp.policies',
  'apexApp.underwriting',
  'apexApp.claims',
  'apexApp.billing',
  'apexApp.documents',
  'apexApp.workflow',
  'apexApp.reports',
  'apexApp.admin',
  'apexApp.notifications',
  'apexApp.audit',
  'apexApp.search',
  'apexApp.integrations',
  'apexApp.workbench'
]);
