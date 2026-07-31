'use strict';

/**
 * MFA verification screen (dev stub accepts any 6-digit code on the API).
 */
angular.module('apexApp')
  .controller('AuthMfaController', [
    '$scope',
    '$state',
    '$stateParams',
    'AuthService',
    function ($scope, $state, $stateParams, AuthService) {
      $scope.code = '';
      $scope.isSubmitting = false;
      $scope.errorMessage = null;
      $scope.challengeId = $stateParams.challengeId ||
        (window.sessionStorage && sessionStorage.getItem('acip_mfa_challenge')) ||
        '';

      $scope.verify = function () {
        if (!$scope.code || String($scope.code).length < 6) {
          $scope.errorMessage = 'Enter the 6-digit verification code.';
          return;
        }

        $scope.isSubmitting = true;
        $scope.errorMessage = null;

        AuthService.verifyMfa($scope.code, $scope.challengeId).then(function (response) {
          if (window.sessionStorage) {
            sessionStorage.removeItem('acip_mfa_challenge');
          }
          $state.go(AuthService.getHomeState(response));
        }).catch(function (error) {
          $scope.errorMessage = (error && error.message) || 'Invalid verification code.';
        }).finally(function () {
          $scope.isSubmitting = false;
        });
      };

      $scope.backToLogin = function () {
        $state.go('auth.login');
      };
    }
  ]);
