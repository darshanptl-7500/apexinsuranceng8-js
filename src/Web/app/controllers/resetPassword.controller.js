'use strict';

/**
 * Reset password — validate token + set new password via Auth API
 */
angular.module('apexApp')
  .controller('ResetPasswordController', [
    '$scope',
    '$state',
    '$stateParams',
    'AuthService',
    function ($scope, $state, $stateParams, AuthService) {
      $scope.token = ($stateParams.token || '').trim();
      $scope.form = {
        password: '',
        confirmPassword: ''
      };
      $scope.isValidating = true;
      $scope.isSubmitting = false;
      $scope.errorMessage = null;
      $scope.successMessage = null;
      $scope.userName = null;
      $scope.tokenValid = false;
      $scope.tokenExpired = false;

      if (!$scope.token) {
        $scope.isValidating = false;
        $scope.errorMessage = 'Missing reset token.';
      } else {
        AuthService.validateResetToken($scope.token)
          .then(function (data) {
            $scope.tokenValid = !!(data && data.valid);
            $scope.tokenExpired = !!(data && data.expired);
            $scope.userName = data && data.userName;
            if (!$scope.tokenValid) {
              $scope.errorMessage = $scope.tokenExpired
                ? 'This reset link has expired or was already used.'
                : 'This reset link is invalid.';
            }
          })
          .catch(function (err) {
            $scope.tokenValid = false;
            $scope.errorMessage = (err && err.message) || 'Unable to validate reset token.';
          })
          .finally(function () {
            $scope.isValidating = false;
          });
      }

      $scope.submit = function () {
        if ($scope.resetForm.$invalid || !$scope.tokenValid) {
          return;
        }
        if ($scope.form.password !== $scope.form.confirmPassword) {
          $scope.errorMessage = 'Passwords do not match.';
          return;
        }
        $scope.isSubmitting = true;
        $scope.errorMessage = null;
        $scope.successMessage = null;

        AuthService.confirmPasswordReset($scope.token, $scope.form.password, $scope.form.confirmPassword)
          .then(function () {
            $scope.successMessage = 'Password updated. You can sign in with your new password.';
            $scope.tokenValid = false;
          })
          .catch(function (err) {
            $scope.errorMessage = (err && err.message) || 'Unable to reset password.';
          })
          .finally(function () {
            $scope.isSubmitting = false;
          });
      };

      $scope.backToLogin = function () {
        $state.go('auth.login');
      };
    }
  ]);
