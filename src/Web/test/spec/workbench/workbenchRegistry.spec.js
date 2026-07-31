'use strict';

/**
 * Unified Workbench — WorkbenchRegistry unit tests (Karma/Jasmine).
 */
describe('WorkbenchRegistry', function () {
  var WorkbenchRegistry;
  var auth = { permissions: {} };

  beforeEach(module('apexApp.workbench', function ($provide) {
    $provide.value('AuthService', {
      hasPermission: function (code) {
        return !!auth.permissions[code];
      }
    });
  }));

  beforeEach(inject(function (_WorkbenchRegistry_) {
    WorkbenchRegistry = _WorkbenchRegistry_;
  }));

  it('returns null for unknown entity type', function () {
    expect(WorkbenchRegistry.get('invoice')).toBeNull();
    expect(WorkbenchRegistry.get(null)).toBeNull();
  });

  it('resolves customer definition with overview and activity tabs', function () {
    var def = WorkbenchRegistry.get('customer');
    expect(def).toBeDefined();
    expect(def.label).toBe('Customer');
    var ids = def.tabs.map(function (t) { return t.id; });
    expect(ids).toContain('overview');
    expect(ids).toContain('activity');
    expect(ids).toContain('related');
  });

  it('resolveTab falls back to overview', function () {
    var tab = WorkbenchRegistry.resolveTab('claim', 'missing');
    expect(tab.id).toBe('overview');
  });

  it('resolveTab finds activity', function () {
    var tab = WorkbenchRegistry.resolveTab('policy', 'activity');
    expect(tab.id).toBe('activity');
    expect(tab.panel).toContain('activity.html');
  });

  it('filters quick actions by permission', function () {
    auth.permissions = { 'claims.view': true };
    var actions = WorkbenchRegistry.actionsFor('customer');
    var ids = actions.map(function (a) { return a.id; });
    expect(ids).toContain('newClaim');
    expect(ids).not.toContain('recordPayment');
  });
});
