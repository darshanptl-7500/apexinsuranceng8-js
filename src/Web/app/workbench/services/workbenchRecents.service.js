'use strict';

/**
 * Recent workbench items — API-backed with localStorage fallback.
 */
angular.module('apexApp.workbench')
  .factory('WorkbenchRecents', [
    '$window',
    '$q',
    'ApiService',
    'ACIP_API',
    'SessionService',
    function ($window, $q, ApiService, ACIP_API, SessionService) {
      var KEY = 'acip_workbench_recents';
      var MAX = 12;

      function userId() {
        var u = SessionService.getUser && SessionService.getUser();
        return (u && u.userId) || null;
      }

      function readLocal() {
        try {
          var raw = $window.localStorage.getItem(KEY);
          var list = raw ? JSON.parse(raw) : [];
          return Array.isArray(list) ? list : [];
        } catch (e) {
          return [];
        }
      }

      function writeLocal(list) {
        try {
          $window.localStorage.setItem(KEY, JSON.stringify(list));
        } catch (e) { /* ignore */ }
      }

      function normalize(items) {
        return (items || []).map(function (x) {
          return {
            entityType: x.entityType,
            entityId: x.entityId,
            title: x.title,
            subtitle: x.subtitle || '',
            status: x.status || x.statusCode || '',
            openedAt: x.openedAt || x.openedDate || null
          };
        });
      }

      return {
        list: function () {
          var params = {};
          var uid = userId();
          if (uid) { params.userId = uid; }
          return ApiService.get(ACIP_API.BASE_URL + '/browse/workspace/recents', { params: params })
            .then(function (data) {
              var items = normalize(data && data.items);
              writeLocal(items.slice(0, MAX));
              return items;
            })
            .catch(function () {
              return readLocal();
            });
        },
        listSync: function () {
          return readLocal();
        },
        push: function (item) {
          if (!item || !item.entityType || !item.entityId) {
            return $q.when(readLocal());
          }
          var local = readLocal().filter(function (x) {
            return !(x.entityType === item.entityType && String(x.entityId) === String(item.entityId));
          });
          local.unshift({
            entityType: item.entityType,
            entityId: item.entityId,
            title: item.title || (item.entityType + ' #' + item.entityId),
            subtitle: item.subtitle || '',
            status: item.status || '',
            openedAt: new Date().toISOString()
          });
          if (local.length > MAX) { local = local.slice(0, MAX); }
          writeLocal(local);

          var body = {
            entityType: item.entityType,
            entityId: item.entityId,
            title: item.title,
            subtitle: item.subtitle,
            status: item.status
          };
          var uid = userId();
          if (uid) { body.userId = uid; }

          return ApiService.post(ACIP_API.BASE_URL + '/browse/workspace/recents', body)
            .then(function (data) {
              var items = normalize(data && data.items);
              writeLocal(items.slice(0, MAX));
              return items;
            })
            .catch(function () {
              return local;
            });
        },
        clear: function () {
          writeLocal([]);
          var params = {};
          var uid = userId();
          if (uid) { params.userId = uid; }
          return ApiService.delete(ACIP_API.BASE_URL + '/browse/workspace/recents', { params: params })
            .then(function () { return []; })
            .catch(function () { return []; });
        }
      };
    }
  ]);
