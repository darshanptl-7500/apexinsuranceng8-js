'use strict';

angular.module('apexApp.workbench')
  .controller('WorkspaceHomeController', [
    '$state',
    'WorkbenchRecents',
    'WorkbenchFavorites',
    function ($state, WorkbenchRecents, WorkbenchFavorites) {
      var vm = this;
      vm.recents = [];
      vm.favorites = [];
      vm.isLoading = true;

      vm.open = function (item) {
        if (!item) { return; }
        $state.go('app.workbench.record', {
          type: item.entityType,
          id: item.entityId,
          tab: 'overview'
        });
      };

      vm.clearRecents = function () {
        WorkbenchRecents.clear().then(function (items) {
          vm.recents = items || [];
        });
      };

      vm.removeFavorite = function (item, $event) {
        if ($event) { $event.stopPropagation(); }
        if (!item) { return; }
        WorkbenchFavorites.remove(item.entityType, item.entityId).then(function (items) {
          vm.favorites = items || [];
        });
      };

      vm.refresh = function () {
        vm.isLoading = true;
        WorkbenchRecents.list().then(function (items) {
          vm.recents = items || [];
        });
        WorkbenchFavorites.list().then(function (items) {
          vm.favorites = items || [];
          vm.isLoading = false;
        }, function () {
          vm.isLoading = false;
        });
      };

      vm.refresh();
    }
  ]);
