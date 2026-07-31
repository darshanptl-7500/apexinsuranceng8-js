'use strict';

angular.module('apexApp')
  .run([
    '$rootScope',
    '$state',
    '$translate',
    'SessionService',
    'AuthService',
    'featureFlag',
    'ACIP_EVENTS',
    'ACIP_SESSION',
    function ($rootScope, $state, $translate, SessionService, AuthService, featureFlag, ACIP_EVENTS, ACIP_SESSION) {

      $rootScope.pageTitle = 'Apex Commercial Insurance Platform';
      $rootScope.globalLoading = false;
      $rootScope.sidebarCollapsed = false;
      $rootScope.isAuthRoute = false;
      $rootScope.currentUser = null;
      $rootScope.homeState = 'app.dashboard.underwriter';
      $rootScope.featureFlags = featureFlag.getAll();
      $rootScope.currentYear = new Date().getFullYear();
      $rootScope.appVersion = '1.0.0';
      $rootScope.appEnvironment = 'DEV';
      $rootScope.$state = $state;

      $rootScope.signOut = function () {
        AuthService.logout({ reason: 'user_initiated' }).then(function () {
          $state.go('auth.login');
        });
      };

      function syncHomeState(user) {
        $rootScope.homeState = AuthService.getHomeState(user);
      }

      function collectPermissions(state) {
        var required = [];
        var current = state;
        while (current) {
          if (current.data && current.data.permission) {
            required.push(current.data.permission);
          }
          current = current.parent;
        }
        return required;
      }

      var loadingCount = 0;

      $rootScope.$on(ACIP_EVENTS.LOADING_START, function () {
        loadingCount++;
        $rootScope.globalLoading = loadingCount > 0;
      });

      $rootScope.$on(ACIP_EVENTS.LOADING_END, function () {
        loadingCount = Math.max(0, loadingCount - 1);
        $rootScope.globalLoading = loadingCount > 0;
      });

      $rootScope.$on(ACIP_EVENTS.SESSION_EXPIRED, function () {
        AuthService.logout({ reason: 'session_expired' });
        $state.go('auth.login', { expired: true });
      });

      $rootScope.$on(ACIP_EVENTS.USER_LOGGED_IN, function (event, user) {
        $rootScope.currentUser = user;
        syncHomeState(user);
        SessionService.startIdleTimer(ACIP_SESSION.IDLE_TIMEOUT_MINUTES);
      });

      $rootScope.$on(ACIP_EVENTS.USER_LOGGED_OUT, function () {
        $rootScope.currentUser = null;
        $rootScope.homeState = 'app.dashboard.underwriter';
        SessionService.stopIdleTimer();
      });

      $rootScope.$on(ACIP_EVENTS.PERMISSION_DENIED, function (event, permission) {
        console.warn('Permission denied:', permission);
      });

      $rootScope.$on('$stateChangeStart', function (event, toState, toParams, fromState) {
        $rootScope.$broadcast(ACIP_EVENTS.ROUTE_CHANGE_START, toState);
        $rootScope.isAuthRoute = toState.name && toState.name.indexOf('auth.') === 0;

        if (toState.data && toState.data.public) {
          return;
        }

        if (!AuthService.isAuthenticated()) {
          event.preventDefault();
          $state.go('auth.login');
          return;
        }

        var required = collectPermissions(toState);
        for (var i = 0; i < required.length; i++) {
          if (!AuthService.hasPermission(required[i])) {
            event.preventDefault();
            $rootScope.$broadcast(ACIP_EVENTS.PERMISSION_DENIED, required[i]);
            if (!fromState || !fromState.name || fromState.name.indexOf('auth.') === 0) {
              $state.go(AuthService.getHomeState());
            }
            return;
          }
        }
      });

      $rootScope.$on('$stateChangeSuccess', function (event, toState) {
        $rootScope.$broadcast(ACIP_EVENTS.ROUTE_CHANGE_SUCCESS, toState);
        if (toState.data && toState.data.pageTitle) {
          $rootScope.pageTitle = toState.data.pageTitle + ' | ACIP';
        }
      });

      // /api/auth/validate is not implemented — restore cookie session as-is
      var existingSession = SessionService.restore();
      if (existingSession && existingSession.token && existingSession.user) {
        $rootScope.currentUser = existingSession.user;
        syncHomeState(existingSession.user);
        SessionService.startIdleTimer(ACIP_SESSION.IDLE_TIMEOUT_MINUTES);
      }

      if (window.ACIP_GLOBAL) {
        window.ACIP_GLOBAL.init({
          appVersion: '1.0.0',
          environment: 'development'
        });
      }
    }
  ]);
