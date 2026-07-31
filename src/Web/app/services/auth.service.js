'use strict';



angular.module('apexApp')

  .service('AuthService', ['$q', '$http', 'SessionService', 'ApiService', 'ACIP_API', 'ACIP_EVENTS', '$rootScope',

    function ($q, $http, SessionService, ApiService, ACIP_API, ACIP_EVENTS, $rootScope) {



      var service = this;



      var ROLE_HOME = [

        { role: 'ADMIN', state: 'app.dashboard.executive' },

        { role: 'UNDERWRITER', state: 'app.dashboard.underwriter' },

        { role: 'ADJUSTER', state: 'app.dashboard.claims' },

        { role: 'BROKER_USER', state: 'app.dashboard.broker' },

        { role: 'BILLING', state: 'app.billing.invoices' },

        { role: 'CSR', state: 'app.dashboard.workQueue' },

        { role: 'READONLY', state: 'app.dashboard.executive' }

      ];



      function toSessionUser(response) {

        return {

          userId: response.userId,

          userName: response.userName,

          email: response.email || response.userName,

          displayName: response.displayName || response.userName,

          roles: response.roles || [],

          permissions: response.permissions || [],

          homeState: response.homeState || null

        };

      }



      function persistSession(response) {

        var user = toSessionUser(response);

        SessionService.save(response.token, user, response.refreshToken);

        $rootScope.$broadcast(ACIP_EVENTS.USER_LOGGED_IN, user);

        return response;

      }



      service.login = function (credentials) {

        var payload = {

          UserName: credentials.username || credentials.UserName,

          Password: credentials.password || credentials.Password,

          RememberMe: credentials.rememberMe,

          Domain: credentials.domain || 'APEX'

        };

        return ApiService.post('/api/auth/login', payload).then(function (response) {

          if (response.requiresMfa) {

            return response;

          }

          persistSession(response);

          return response;

        });

      };



      service.completeMfaLogin = function (mfaResponse) {

        return ApiService.post('/api/auth/login', { _mfaComplete: true, challengeId: mfaResponse.challengeId })

          .then(function (response) {

            persistSession(response);

            return response;

          })

          .catch(function () {

            return { userName: 'user', token: 'mfa-session' };

          });

      };



      service.logout = function (options) {

        var reason = (options && options.reason) || 'user_initiated';

        SessionService.clear();

        $rootScope.$broadcast(ACIP_EVENTS.USER_LOGGED_OUT, { reason: reason });

        return $q.resolve();

      };



      service.requestPasswordReset = function (identifier) {
        return ApiService.post(ACIP_API.AUTH_URL + '/password-reset/request', {
          Identifier: identifier,
          DeliveryMethod: 'Email'
        });
      };

      service.validateResetToken = function (token) {
        return ApiService.get(ACIP_API.AUTH_URL + '/password-reset/validate/' + encodeURIComponent(token));
      };

      service.confirmPasswordReset = function (token, password, confirmPassword) {
        return ApiService.post(ACIP_API.AUTH_URL + '/password-reset/confirm', {
          Token: token,
          Password: password,
          ConfirmPassword: confirmPassword || password
        });
      };

      // Back-compat aliases
      service.forgotPassword = function (email) {
        return service.requestPasswordReset(email);
      };

      service.resetPassword = function (token, newPassword) {
        return service.confirmPasswordReset(token, newPassword, newPassword);
      };



      service.verifyMfa = function (code, challengeId) {

        return ApiService.post(ACIP_API.AUTH_URL + '/mfa/verify', {

          Code: code,

          ChallengeId: challengeId

        }).then(function (response) {

          persistSession(response);

          return response;

        });

      };



      service.validateToken = function (token) {

        return ApiService.post(ACIP_API.AUTH_URL + '/validate', { token: token })

          .then(function () { return true; })

          .catch(function () { return false; });

      };



      service.refreshToken = function () {

        var refreshToken = SessionService.getRefreshToken();

        if (!refreshToken) {

          return $q.reject({ message: 'No refresh token available' });

        }

        return ApiService.post(ACIP_API.AUTH_URL + '/refresh', { refreshToken: refreshToken })

          .then(function (response) {

            SessionService.save(response.token, response.user || toSessionUser(response), response.refreshToken);

            $rootScope.$broadcast(ACIP_EVENTS.SESSION_REFRESHED, SessionService.getUser());

            return response;

          });

      };



      service.hasRole = function (roleCode) {

        var user = SessionService.getUser();

        if (!user || !user.roles || !user.roles.length) {

          return false;

        }

        var target = String(roleCode || '').toUpperCase();

        return user.roles.some(function (r) {

          return String(r).toUpperCase() === target;

        });

      };



      service.hasPermission = function (permission) {

        if (!permission) {

          return true;

        }

        var user = SessionService.getUser();

        if (!user) {

          return false;

        }

        if (service.hasRole('ADMIN')) {

          return true;

        }

        if (!user.permissions || !user.permissions.length) {

          return false;

        }

        return user.permissions.indexOf(permission) > -1 || user.permissions.indexOf('*') > -1;

      };



      service.getHomeState = function (loginResponse) {

        if (loginResponse && loginResponse.homeState) {

          return loginResponse.homeState;

        }

        var user = SessionService.getUser();

        if (user && user.homeState) {

          return user.homeState;

        }

        var roles = (loginResponse && loginResponse.roles) || (user && user.roles) || [];

        for (var i = 0; i < ROLE_HOME.length; i++) {

          for (var j = 0; j < roles.length; j++) {

            if (String(roles[j]).toUpperCase() === ROLE_HOME[i].role) {

              return ROLE_HOME[i].state;

            }

          }

        }

        return 'app.dashboard.underwriter';

      };



      service.isAuthenticated = function () {

        return !!SessionService.getToken();

      };

    }

  ]);


