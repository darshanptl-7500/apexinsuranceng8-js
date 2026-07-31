'use strict';

/**
 * Workbench favorites — API-backed with localStorage fallback.
 */
angular.module('apexApp.workbench')
  .factory('WorkbenchFavorites', [
    '$window',
    '$q',
    'ApiService',
    'ACIP_API',
    'SessionService',
    function ($window, $q, ApiService, ACIP_API, SessionService) {
      var KEY = 'acip_workbench_favorites';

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
            status: x.status || ''
          };
        });
      }

      function keyOf(type, id) {
        return String(type).toLowerCase() + ':' + id;
      }

      return {
        list: function () {
          var params = {};
          var uid = userId();
          if (uid) { params.userId = uid; }
          return ApiService.get(ACIP_API.BASE_URL + '/browse/workspace/favorites', { params: params })
            .then(function (data) {
              var items = normalize(data && data.items);
              writeLocal(items);
              return items;
            })
            .catch(function () {
              return readLocal();
            });
        },
        listSync: function () {
          return readLocal();
        },
        isFavorite: function (type, id) {
          var local = readLocal();
          for (var i = 0; i < local.length; i++) {
            if (local[i].entityType === type && String(local[i].entityId) === String(id)) {
              return $q.when(true);
            }
          }
          var params = {};
          var uid = userId();
          if (uid) { params.userId = uid; }
          return ApiService.get(
            ACIP_API.BASE_URL + '/browse/workspace/favorites/check/' + encodeURIComponent(type) + '/' + id,
            { params: params }
          ).then(function (data) {
            return !!(data && data.isFavorite);
          }).catch(function () {
            return false;
          });
        },
        add: function (item) {
          if (!item || !item.entityType || !item.entityId) {
            return $q.when(readLocal());
          }
          var body = {
            entityType: item.entityType,
            entityId: item.entityId,
            title: item.title,
            subtitle: item.subtitle,
            status: item.status
          };
          var uid = userId();
          if (uid) { body.userId = uid; }

          return ApiService.post(ACIP_API.BASE_URL + '/browse/workspace/favorites', body)
            .then(function (data) {
              var items = normalize(data && data.items);
              writeLocal(items);
              return items;
            })
            .catch(function () {
              var local = readLocal().filter(function (x) {
                return keyOf(x.entityType, x.entityId) !== keyOf(item.entityType, item.entityId);
              });
              local.unshift({
                entityType: item.entityType,
                entityId: item.entityId,
                title: item.title,
                subtitle: item.subtitle || '',
                status: item.status || ''
              });
              writeLocal(local);
              return local;
            });
        },
        remove: function (type, id) {
          var params = {};
          var uid = userId();
          if (uid) { params.userId = uid; }
          return ApiService.delete(
            ACIP_API.BASE_URL + '/browse/workspace/favorites/' + encodeURIComponent(type) + '/' + id,
            { params: params }
          ).then(function (data) {
            var items = normalize(data && data.items);
            writeLocal(items);
            return items;
          }).catch(function () {
            var local = readLocal().filter(function (x) {
              return !(x.entityType === type && String(x.entityId) === String(id));
            });
            writeLocal(local);
            return local;
          });
        }
      };
    }
  ]);
