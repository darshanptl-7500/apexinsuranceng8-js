'use strict';

/**
 * Sidebar hooks for Workspace + recent / favorite items.
 */
angular.module('apexApp.workbench')
  .controller('WorkbenchNavController', [
    '$scope',
    '$state',
    'WorkbenchRecents',
    'WorkbenchFavorites',
    function ($scope, $state, WorkbenchRecents, WorkbenchFavorites) {
      var vm = this;
      vm.recents = [];
      vm.favorites = [];

      vm.refresh = function () {
        WorkbenchRecents.list().then(function (items) {
          vm.recents = (items || []).slice(0, 6);
        }, function () {
          vm.recents = WorkbenchRecents.listSync().slice(0, 6);
        });
        WorkbenchFavorites.list().then(function (items) {
          vm.favorites = (items || []).slice(0, 6);
        }, function () {
          vm.favorites = WorkbenchFavorites.listSync().slice(0, 6);
        });
      };

      vm.open = function (item) {
        if (!item) { return; }
        $state.go('app.workbench.record', {
          type: item.entityType,
          id: item.entityId,
          tab: 'overview'
        });
      };

      vm.refresh();
      $scope.$on('$stateChangeSuccess', function () {
        vm.refresh();
      });
    }
  ]);
