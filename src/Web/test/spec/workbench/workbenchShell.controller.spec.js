'use strict';

/**
 * Unified Workbench — WorkbenchShellController unit tests (Karma/Jasmine).
 */
describe('WorkbenchShellController', function () {
  var $controller;
  var $rootScope;
  var $q;
  var $state;
  var ctxState;
  var WorkbenchContext;
  var WorkbenchRegistry;

  beforeEach(module('apexApp.workbench', function ($provide) {
    ctxState = {
      entityType: 'customer',
      entityId: 1,
      record: {
        entityType: 'customer',
        entityId: 1,
        title: 'Acme',
        status: 'Active',
        summary: { customerNumber: 'CUST-1', legalName: 'Acme' }
      },
      related: { groups: [] },
      activeTab: { id: 'overview', panel: 'views/workbench/panels/overview.html' },
      isFavorite: false,
      isLoading: false,
      error: null,
      activityCategory: 'ALL'
    };

    WorkbenchContext = {
      getState: function () { return ctxState; },
      load: function () { return $q.when(ctxState); },
      loadActivity: jasmine.createSpy('loadActivity').and.callFake(function () { return $q.when({}); }),
      findGroup: function () { return null; },
      toggleFavorite: jasmine.createSpy('toggleFavorite').and.callFake(function () {
        ctxState.isFavorite = !ctxState.isFavorite;
        return $q.when(ctxState.isFavorite);
      })
    };

    WorkbenchRegistry = {
      get: function () {
        return {
          label: 'Customer',
          tabs: [{ id: 'overview', label: 'Overview' }]
        };
      },
      actionsFor: function () {
        return [{ id: 'newClaim', label: 'New Claim', state: 'app.claims.create' }];
      }
    };

    $provide.value('WorkbenchContext', WorkbenchContext);
    $provide.value('WorkbenchRegistry', WorkbenchRegistry);
    $provide.value('AuthService', {
      hasPermission: function () { return true; }
    });
    $provide.value('$stateParams', { type: 'customer', id: 1, tab: 'overview' });
    $provide.value('$state', {
      go: jasmine.createSpy('go')
    });
  }));

  beforeEach(inject(function (_$controller_, _$rootScope_, _$q_, _$state_) {
    $controller = _$controller_;
    $rootScope = _$rootScope_;
    $q = _$q_;
    $state = _$state_;
  }));

  function createVm() {
    var vm = $controller('WorkbenchShellController', {
      $scope: $rootScope.$new()
    });
    $rootScope.$digest();
    return vm;
  }

  it('loads context and builds summary entries', function () {
    var vm = createVm();
    expect(vm.ctx.record.title).toBe('Acme');
    expect(vm.summaryEntries.length).toBeGreaterThan(0);
    expect(vm.actions.length).toBe(1);
  });

  it('selectTab navigates to workbench tab', function () {
    var vm = createVm();
    vm.selectTab({ id: 'activity' });
    expect($state.go).toHaveBeenCalledWith('app.workbench.record', {
      type: 'customer',
      id: 1,
      tab: 'activity'
    });
  });

  it('openLegacy routes to classic customer detail', function () {
    var vm = createVm();
    vm.openLegacy();
    expect($state.go).toHaveBeenCalledWith('app.customers.classic', { customerId: 1 });
  });

  it('runAction navigates to action state', function () {
    var vm = createVm();
    vm.runAction({ id: 'newClaim', state: 'app.claims.create' });
    expect($state.go).toHaveBeenCalledWith('app.claims.create', {});
  });
});
