'use strict';

/**
 * LoginController - Classic $scope pattern (legacy)
 * TODO(2017-08): Migrate to controllerAs syntax
 */
angular.module('apexApp')
  .controller('LoginController', [
    '$scope',
    '$state',
    '$stateParams',
    '$translate',
    'AuthService',
    'featureFlag',
    function ($scope, $state, $stateParams, $translate, AuthService, featureFlag) {

      $scope.credentials = {
        username: '',
        password: '',
        rememberMe: false
      };

      $scope.isSubmitting = false;
      $scope.errorMessage = null;
      $scope.sessionExpired = $stateParams.expired === 'true' || $stateParams.expired === true;
      $scope.mfaEnabled = featureFlag.isEnabled('ENABLE_MFA');

      if ($scope.sessionExpired) {
        $scope.errorMessage = 'Your session has expired. Please sign in again.';
      }

      $scope.login = function () {
        if ($scope.loginForm.$invalid) {
          return;
        }

        $scope.isSubmitting = true;
        $scope.errorMessage = null;

        AuthService.login($scope.credentials).then(function (response) {
          if ($scope.mfaEnabled && response.requiresMfa) {
            if (window.sessionStorage && response.challengeId) {
              sessionStorage.setItem('acip_mfa_challenge', response.challengeId);
            }
            $state.go('auth.mfa', { challengeId: response.challengeId });
          } else {
            $state.go(AuthService.getHomeState(response));
          }
        }).catch(function (error) {
          $scope.errorMessage = error.message || 'Invalid username or password.';
        }).finally(function () {
          $scope.isSubmitting = false;
        });
      };

      $scope.goToForgotPassword = function () {
        var email = ($scope.credentials && $scope.credentials.username) || '';
        $state.go('auth.forgotPassword', email ? { email: email } : {});
      };

      // Legacy jQuery binding - FIXME(2019-06): Remove when form validation is sufficient
      if (window.ACIP_DOM) {
        ACIP_DOM.bindEnterKey('#loginForm', function () {
          $scope.$apply(function () {
            $scope.login();
          });
        });
      }
    }
  ]);
