'use strict';

angular.module('apexApp.workbench')
  .controller('WorkbenchShellController', [
    '$state',
    '$stateParams',
    'WorkbenchContext',
    'WorkbenchRegistry',
    'AuthService',
    function ($state, $stateParams, WorkbenchContext, WorkbenchRegistry, AuthService) {
      var vm = this;

      vm.ctx = WorkbenchContext.getState();
      vm.registry = null;
      vm.actions = [];
      vm.summaryEntries = [];
      vm.groupItems = [];
      vm.groupLabel = '';
      vm.activityCategories = ['ALL', 'Status', 'Financial', 'Documents', 'Workflow'];

      vm.selectTab = selectTab;
      vm.openRelated = openRelated;
      vm.openCrumb = openCrumb;
      vm.openLegacy = openLegacy;
      vm.runAction = runAction;
      vm.toggleFavorite = toggleFavorite;
      vm.setActivityCategory = setActivityCategory;
      vm.refresh = refresh;

      activate();

      function activate() {
        refresh();
      }

      function refresh() {
        var type = $stateParams.type;
        var id = $stateParams.id;
        var tab = $stateParams.tab || 'overview';
        vm.registry = WorkbenchRegistry.get(type);
        vm.actions = WorkbenchRegistry.actionsFor(type);

        return WorkbenchContext.load(type, id, tab)
          .then(function () {
            vm.summaryEntries = buildSummaryEntries(vm.ctx.record && vm.ctx.record.summary);
            syncGroupPanel();
          })
          .catch(function () {
            vm.summaryEntries = [];
            vm.groupItems = [];
          });
      }

      function selectTab(tab) {
        if (!tab || !vm.ctx.record) { return; }
        $state.go('app.workbench.record', {
          type: vm.ctx.entityType,
          id: vm.ctx.entityId,
          tab: tab.id
        });
      }

      function syncGroupPanel() {
        var tab = vm.ctx.activeTab;
        vm.groupItems = [];
        vm.groupLabel = '';
        if (!tab || !tab.groupKey) { return; }
        var group = WorkbenchContext.findGroup(tab.groupKey);
        if (group) {
          vm.groupLabel = group.label;
          vm.groupItems = group.items || [];
        }
      }

      function setActivityCategory(cat) {
        WorkbenchContext.loadActivity(cat);
      }

      function toggleFavorite() {
        WorkbenchContext.toggleFavorite();
      }

      function runAction(action) {
        if (!action || !vm.ctx.record) { return; }
        if (action.permission && !AuthService.hasPermission(action.permission)) { return; }

        if (action.classic) {
          openLegacy();
          return;
        }

        if (action.workbenchFrom === 'customer' && vm.ctx.record.summary && vm.ctx.record.summary.customerId) {
          $state.go('app.workbench.record', {
            type: 'customer',
            id: vm.ctx.record.summary.customerId,
            tab: 'overview'
          });
          return;
        }
        if (action.workbenchFrom === 'policy' && vm.ctx.record.summary && vm.ctx.record.summary.policyId) {
          $state.go('app.workbench.record', {
            type: 'policy',
            id: vm.ctx.record.summary.policyId,
            tab: 'overview'
          });
          return;
        }

        if (action.state) {
          var params = {};
          if (action.paramsFrom === 'policyId') {
            params.policyId = vm.ctx.entityId;
          } else if (action.paramsFrom === 'submissionId') {
            params.submissionId = vm.ctx.entityId;
          } else if (action.paramsFrom === 'claimId') {
            params.claimId = vm.ctx.entityId;
          } else if (action.paramsFrom === 'customerId') {
            params.customerId = vm.ctx.entityId;
          }
          $state.go(action.state, params);
        }
      }

      function openRelated(item) {
        if (!item) { return; }
        if (item.sref) {
          $state.go(item.sref, item.srefParams || {});
          return;
        }
        if (item.entityType && item.entityId) {
          $state.go('app.workbench.record', {
            type: item.entityType,
            id: item.entityId,
            tab: 'overview'
          });
        }
      }

      function openCrumb(crumb) {
        if (!crumb || !crumb.sref) { return; }
        $state.go(crumb.sref, crumb.srefParams || {});
      }

      function openLegacy() {
        if (!vm.ctx.record) { return; }
        var t = vm.ctx.entityType;
        var id = vm.ctx.entityId;
        if (t === 'customer') {
          $state.go('app.customers.classic', { customerId: id });
        } else if (t === 'policy') {
          $state.go('app.policies.classic', { policyId: id });
        } else if (t === 'claim') {
          $state.go('app.claims.classic', { claimId: id });
        } else if (t === 'submission') {
          $state.go('app.underwriting.submission', { submissionId: id });
        }
      }

      function buildSummaryEntries(summary) {
        if (!summary) { return []; }
        var order = Object.keys(summary);
        var labels = {
          customerNumber: 'Customer #',
          legalName: 'Legal name',
          dbaName: 'DBA',
          status: 'Status',
          customerType: 'Type',
          brokerName: 'Broker',
          underwriterName: 'Underwriter',
          industryCode: 'Industry',
          naicsCode: 'NAICS',
          annualRevenue: 'Annual revenue',
          employeeCount: 'Employees',
          policyCount: 'Policies',
          claimCount: 'Claims',
          submissionCount: 'Submissions',
          invoiceCount: 'Invoices',
          policyNumber: 'Policy #',
          effectiveDate: 'Effective',
          expirationDate: 'Expiration',
          writtenPremium: 'Written premium',
          annualPremium: 'Annual premium',
          currencyCode: 'Currency',
          customerName: 'Customer',
          productName: 'Product',
          lineOfBusiness: 'Line of business',
          claimNumber: 'Claim #',
          claimType: 'Claim type',
          lossDate: 'Loss date',
          reportedDate: 'Reported',
          totalIncurred: 'Incurred',
          totalPaid: 'Paid',
          totalReserved: 'Reserved',
          adjusterName: 'Adjuster',
          submissionNumber: 'Submission #',
          receivedDate: 'Received',
          targetEffectiveDate: 'Target effective',
          productCode: 'Product code'
        };
        var skip = { primaryBrokerId: true, customerId: true, policyId: true };
        var entries = [];
        for (var i = 0; i < order.length; i++) {
          var key = order[i];
          if (skip[key]) { continue; }
          var val = summary[key];
          if (val === null || val === undefined || val === '') { continue; }
          entries.push({
            key: key,
            label: labels[key] || key,
            value: val
          });
        }
        return entries;
      }
    }
  ]);
