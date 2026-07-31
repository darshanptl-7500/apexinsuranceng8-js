'use strict';

/**
 * Entity type → tabs / labels / panel templates / quick actions for the unified workbench shell.
 */
angular.module('apexApp.workbench')
  .factory('WorkbenchRegistry', ['AuthService', function (AuthService) {
    var defs = {
      customer: {
        label: 'Customer',
        listState: 'app.customers.list',
        permission: 'customers.view',
        tabs: [
          { id: 'overview', label: 'Overview', panel: 'views/workbench/panels/overview.html' },
          { id: 'policies', label: 'Policies', panel: 'views/workbench/panels/related-group.html', groupKey: 'policies' },
          { id: 'claims', label: 'Claims', panel: 'views/workbench/panels/related-group.html', groupKey: 'claims' },
          { id: 'submissions', label: 'Submissions', panel: 'views/workbench/panels/related-group.html', groupKey: 'submissions' },
          { id: 'invoices', label: 'Invoices', panel: 'views/workbench/panels/related-group.html', groupKey: 'invoices' },
          { id: 'activity', label: 'Activity', panel: 'views/workbench/panels/activity.html' },
          { id: 'related', label: 'Related', panel: 'views/workbench/panels/related-all.html' }
        ],
        actions: [
          { id: 'newClaim', label: 'New Claim', icon: 'glyphicon-fire', permission: 'claims.view', state: 'app.claims.create' },
          { id: 'newSubmission', label: 'New Submission', icon: 'glyphicon-check', permission: 'underwriting.view', state: 'app.underwriting.create' },
          { id: 'newPolicy', label: 'New Policy', icon: 'glyphicon-file', permission: 'policies.view', state: 'app.policies.create' },
          { id: 'recordPayment', label: 'Record Payment', icon: 'glyphicon-usd', permission: 'billing.view', state: 'app.billing.payments' },
          { id: 'newTask', label: 'New Task', icon: 'glyphicon-plus', permission: 'workflow.view', state: 'app.dashboard.newTask' }
        ]
      },
      policy: {
        label: 'Policy',
        listState: 'app.policies.list',
        permission: 'policies.view',
        tabs: [
          { id: 'overview', label: 'Overview', panel: 'views/workbench/panels/overview.html' },
          { id: 'claims', label: 'Claims', panel: 'views/workbench/panels/related-group.html', groupKey: 'claims' },
          { id: 'activity', label: 'Activity', panel: 'views/workbench/panels/activity.html' },
          { id: 'related', label: 'Related', panel: 'views/workbench/panels/related-all.html' }
        ],
        actions: [
          { id: 'newClaim', label: 'New Claim', icon: 'glyphicon-fire', permission: 'claims.view', state: 'app.claims.create' },
          { id: 'endorse', label: 'Endorse (MTA)', icon: 'glyphicon-pencil', permission: 'policies.view', state: 'app.policies.endorse', paramsFrom: 'policyId' },
          { id: 'recordPayment', label: 'Record Payment', icon: 'glyphicon-usd', permission: 'billing.view', state: 'app.billing.payments' }
        ]
      },
      claim: {
        label: 'Claim',
        listState: 'app.claims.list',
        permission: 'claims.view',
        tabs: [
          { id: 'overview', label: 'Overview', panel: 'views/workbench/panels/overview.html' },
          { id: 'activity', label: 'Activity', panel: 'views/workbench/panels/activity.html' },
          { id: 'related', label: 'Related', panel: 'views/workbench/panels/related-all.html' }
        ],
        actions: [
          { id: 'openClassic', label: 'Reserves & Payments', icon: 'glyphicon-list-alt', permission: 'claims.view', classic: true },
          { id: 'openPolicy', label: 'Open Policy', icon: 'glyphicon-file', permission: 'policies.view', workbenchFrom: 'policy' },
          { id: 'openCustomer', label: 'Open Customer', icon: 'glyphicon-user', permission: 'customers.view', workbenchFrom: 'customer' },
          { id: 'newTask', label: 'New Task', icon: 'glyphicon-plus', permission: 'workflow.view', state: 'app.dashboard.newTask' }
        ]
      },
      submission: {
        label: 'Submission',
        listState: 'app.underwriting.queue',
        permission: 'underwriting.view',
        tabs: [
          { id: 'overview', label: 'Overview', panel: 'views/workbench/panels/overview.html' },
          { id: 'activity', label: 'Activity', panel: 'views/workbench/panels/activity.html' },
          { id: 'related', label: 'Related', panel: 'views/workbench/panels/related-all.html' }
        ],
        actions: [
          { id: 'rate', label: 'Rate Worksheet', icon: 'glyphicon-calculator', permission: 'underwriting.view', state: 'app.underwriting.rating', paramsFrom: 'submissionId' },
          { id: 'openClassic', label: 'Submission Review', icon: 'glyphicon-eye-open', permission: 'underwriting.view', state: 'app.underwriting.submission', paramsFrom: 'submissionId' },
          { id: 'openCustomer', label: 'Open Customer', icon: 'glyphicon-user', permission: 'customers.view', workbenchFrom: 'customer' }
        ]
      }
    };

    function allowedActions(type) {
      var def = defs[String(type || '').toLowerCase()];
      if (!def || !def.actions) { return []; }
      return def.actions.filter(function (a) {
        return !a.permission || AuthService.hasPermission(a.permission);
      });
    }

    return {
      get: function (type) {
        if (!type) { return null; }
        return defs[String(type).toLowerCase()] || null;
      },
      resolveTab: function (type, tabId) {
        var def = this.get(type);
        if (!def || !def.tabs.length) { return null; }
        var id = (tabId || 'overview').toLowerCase();
        for (var i = 0; i < def.tabs.length; i++) {
          if (def.tabs[i].id === id) { return def.tabs[i]; }
        }
        return def.tabs[0];
      },
      actionsFor: allowedActions,
      allTypes: function () {
        return Object.keys(defs);
      }
    };
  }]);
