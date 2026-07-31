'use strict';

/**
 * Forgot password — request reset token via Auth API
 */
angular.module('apexApp')
  .controller('ForgotPasswordController', [
    '$scope',
    '$state',
    '$stateParams',
    'AuthService',
    function ($scope, $state, $stateParams, AuthService) {
      $scope.form = {
        identifier: ($stateParams.email || '').trim()
      };
      $scope.isSubmitting = false;
      $scope.errorMessage = null;
      $scope.successMessage = null;
      $scope.resetUrl = null;
      $scope.resetToken = null;

      $scope.submit = function () {
        if ($scope.forgotForm.$invalid) {
          return;
        }
        $scope.isSubmitting = true;
        $scope.errorMessage = null;
        $scope.successMessage = null;
        $scope.resetUrl = null;
        $scope.resetToken = null;

        AuthService.requestPasswordReset($scope.form.identifier)
          .then(function (data) {
            $scope.successMessage = (data && data.message) ||
              'If an account exists for that identifier, a reset link has been issued.';
            if (data && data.resetToken) {
              $scope.resetToken = data.resetToken;
              $scope.resetUrl = data.resetUrl || ('/#!/auth/reset-password/' + data.resetToken);
            }
          })
          .catch(function (err) {
            $scope.errorMessage = (err && err.message) || 'Unable to request password reset.';
          })
          .finally(function () {
            $scope.isSubmitting = false;
          });
      };

      $scope.goReset = function () {
        if ($scope.resetToken) {
          $state.go('auth.resetPassword', { token: $scope.resetToken });
        }
      };

      $scope.backToLogin = function () {
        $state.go('auth.login');
      };
    }
  ]);
