'use strict';

angular.module('apexApp')
  .service('SessionService', ['$cookies', '$interval', '$rootScope', 'ACIP_SESSION', 'ACIP_EVENTS',
    function ($cookies, $interval, $rootScope, ACIP_SESSION, ACIP_EVENTS) {

      var service = this;
      var idleTimer = null;
      var warningTimer = null;

      service.save = function (token, user, refreshToken) {
        $cookies.put(ACIP_SESSION.TOKEN_KEY, token);
        $cookies.putObject(ACIP_SESSION.USER_KEY, user);
        if (refreshToken) {
          $cookies.put(ACIP_SESSION.REFRESH_KEY, refreshToken);
        }
        // Legacy localStorage backup - TODO(2017-09): Remove after cookie migration
        try {
          localStorage.setItem(ACIP_SESSION.TOKEN_KEY, token);
        } catch (e) { /* IE private mode */ }
      };

      service.restore = function () {
        var token = $cookies.get(ACIP_SESSION.TOKEN_KEY);
        var user = $cookies.getObject(ACIP_SESSION.USER_KEY);
        if (!token) {
          // Fallback to localStorage
          try {
            token = localStorage.getItem(ACIP_SESSION.TOKEN_KEY);
          } catch (e) { /* ignore */ }
        }
        if (token && user) {
          return { token: token, user: user };
        }
        return null;
      };

      service.clear = function () {
        $cookies.remove(ACIP_SESSION.TOKEN_KEY);
        $cookies.remove(ACIP_SESSION.USER_KEY);
        $cookies.remove(ACIP_SESSION.REFRESH_KEY);
        try {
          localStorage.removeItem(ACIP_SESSION.TOKEN_KEY);
        } catch (e) { /* ignore */ }
      };

      service.getToken = function () {
        return $cookies.get(ACIP_SESSION.TOKEN_KEY);
      };

      service.getRefreshToken = function () {
        return $cookies.get(ACIP_SESSION.REFRESH_KEY);
      };

      service.getUser = function () {
        return $cookies.getObject(ACIP_SESSION.USER_KEY);
      };

      service.startIdleTimer = function (timeoutMinutes) {
        service.stopIdleTimer();
        var warningMs = (timeoutMinutes - ACIP_SESSION.WARNING_BEFORE_LOGOUT_MINUTES) * 60 * 1000;
        var logoutMs = timeoutMinutes * 60 * 1000;

        if (warningMs > 0) {
          warningTimer = $interval(function () {
            // FIXME(2020-11): Show idle warning modal instead of console
            console.warn('Session will expire soon due to inactivity.');
          }, warningMs, 1);
        }

        idleTimer = $interval(function () {
          $rootScope.$broadcast(ACIP_EVENTS.SESSION_EXPIRED);
        }, logoutMs, 1);
      };

      service.stopIdleTimer = function () {
        if (idleTimer) {
          $interval.cancel(idleTimer);
          idleTimer = null;
        }
        if (warningTimer) {
          $interval.cancel(warningTimer);
          warningTimer = null;
        }
      };

      service.resetIdleTimer = function (timeoutMinutes) {
        if (idleTimer) {
          service.startIdleTimer(timeoutMinutes || ACIP_SESSION.IDLE_TIMEOUT_MINUTES);
        }
      };
    }
  ]);
