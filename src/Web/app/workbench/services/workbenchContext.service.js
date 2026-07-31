'use strict';

/**
 * Loads / caches current workbench record + related groups + activity for the shell.
 */
angular.module('apexApp.workbench')
  .factory('WorkbenchContext', [
    '$q',
    'ApiService',
    'ACIP_API',
    'WorkbenchRegistry',
    'WorkbenchRecents',
    'WorkbenchFavorites',
    function ($q, ApiService, ACIP_API, WorkbenchRegistry, WorkbenchRecents, WorkbenchFavorites) {
      var state = {
        entityType: null,
        entityId: null,
        record: null,
        related: null,
        activity: null,
        activityCategory: 'ALL',
        isFavorite: false,
        activeTab: null,
        isLoading: false,
        error: null
      };

      function baseUrl(type, id) {
        return ACIP_API.BASE_URL + '/browse/workbench/' + encodeURIComponent(type) + '/' + encodeURIComponent(id);
      }

      function load(type, id, tabId) {
        var def = WorkbenchRegistry.get(type);
        if (!def) {
          state.error = 'Unsupported workbench type: ' + type;
          state.record = null;
          state.related = null;
          state.activity = null;
          return $q.reject(new Error(state.error));
        }

        state.isLoading = true;
        state.error = null;
        state.entityType = String(type).toLowerCase();
        state.entityId = Number(id);
        state.activeTab = WorkbenchRegistry.resolveTab(state.entityType, tabId);
        state.activityCategory = 'ALL';

        return ApiService.get(baseUrl(state.entityType, state.entityId))
          .then(function (record) {
            state.record = record;
            WorkbenchRecents.push({
              entityType: record.entityType,
              entityId: record.entityId,
              title: record.title,
              subtitle: record.subtitle,
              status: record.status
            });
            return $q.all({
              related: ApiService.get(baseUrl(state.entityType, state.entityId) + '/related'),
              fav: WorkbenchFavorites.isFavorite(state.entityType, state.entityId)
            });
          })
          .then(function (pack) {
            state.related = pack.related;
            state.isFavorite = !!pack.fav;
            state.isLoading = false;
            if (state.activeTab && state.activeTab.id === 'activity') {
              return loadActivity('ALL').then(function () { return state; });
            }
            return state;
          })
          .catch(function (err) {
            state.isLoading = false;
            state.record = null;
            state.related = null;
            state.activity = null;
            state.error = (err && (err.message || err.statusText)) || 'Unable to load workbench record.';
            return $q.reject(err);
          });
      }

      function loadActivity(category) {
        if (!state.entityType || !state.entityId) {
          return $q.when(null);
        }
        state.activityCategory = category || 'ALL';
        var params = { page: 1, pageSize: 50 };
        if (state.activityCategory && state.activityCategory !== 'ALL') {
          params.category = state.activityCategory;
        }
        return ApiService.get(baseUrl(state.entityType, state.entityId) + '/activity', { params: params })
          .then(function (data) {
            state.activity = data;
            return data;
          })
          .catch(function () {
            state.activity = { items: [], total: 0, category: state.activityCategory };
            return state.activity;
          });
      }

      function findGroup(key) {
        if (!state.related || !state.related.groups) { return null; }
        for (var i = 0; i < state.related.groups.length; i++) {
          if (state.related.groups[i].key === key) {
            return state.related.groups[i];
          }
        }
        return null;
      }

      function toggleFavorite() {
        if (!state.record) { return $q.when(false); }
        var rec = state.record;
        if (state.isFavorite) {
          return WorkbenchFavorites.remove(rec.entityType, rec.entityId).then(function () {
            state.isFavorite = false;
            return false;
          });
        }
        return WorkbenchFavorites.add({
          entityType: rec.entityType,
          entityId: rec.entityId,
          title: rec.title,
          subtitle: rec.subtitle,
          status: rec.status
        }).then(function () {
          state.isFavorite = true;
          return true;
        });
      }

      return {
        getState: function () { return state; },
        load: load,
        loadActivity: loadActivity,
        findGroup: findGroup,
        toggleFavorite: toggleFavorite
      };
    }
  ]);
