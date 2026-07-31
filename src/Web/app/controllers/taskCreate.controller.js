'use strict';

/**
 * New Work Queue Task intake form.
 */
angular.module('apexApp')
  .controller('TaskCreateController', [
    '$state',
    '$timeout',
    'ApiService',
    'ACIP_API',
    function ($state, $timeout, ApiService, ACIP_API) {
      var vm = this;

      vm.form = {
        taskName: '',
        priorityCode: 'Normal',
        entityType: 'Task',
        entityId: null,
        dueDate: formatDateTimeLocal(hoursFromNow(24)),
        assignedToUserId: '',
        notes: ''
      };

      vm.priorities = ['High', 'Normal', 'Low'];
      vm.entityTypes = ['Task', 'Claim', 'Policy', 'Customer', 'Submission', 'Invoice'];
      vm.assignees = [];
      vm.isLoadingAssignees = false;
      vm.isSubmitting = false;
      vm.error = null;
      vm.success = null;

      vm.back = function () {
        if ($state.includes('app.workflow')) {
          $state.go('app.workflow.tasks');
        } else {
          $state.go('app.dashboard.workQueue');
        }
      };

      vm.submit = function () {
        vm.error = null;
        vm.success = null;

        if (!vm.form.taskName || !String(vm.form.taskName).trim()) {
          vm.error = 'Task name is required.';
          return;
        }

        vm.isSubmitting = true;
        var payload = {
          taskName: vm.form.taskName,
          priorityCode: vm.form.priorityCode,
          entityType: vm.form.entityType,
          entityId: vm.form.entityId ? Number(vm.form.entityId) : 0,
          dueDate: toIsoDate(vm.form.dueDate),
          assignedToUserId: vm.form.assignedToUserId ? Number(vm.form.assignedToUserId) : null,
          notes: vm.form.notes
        };

        ApiService.post(ACIP_API.BASE_URL + '/dashboard/workQueue/tasks', payload)
          .then(function (created) {
            vm.success = 'Task ' + (created.taskCode || created.id) + ' created.';
            $timeout(function () {
              if ($state.includes('app.workflow')) {
                $state.go('app.workflow.tasks');
              } else {
                $state.go('app.dashboard.workQueue');
              }
            }, 500);
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create task.';
          })
          .finally(function () {
            vm.isSubmitting = false;
          });
      };

      loadAssignees();

      function loadAssignees() {
        vm.isLoadingAssignees = true;
        ApiService.get(ACIP_API.BASE_URL + '/browse/workflow/assignees')
          .then(function (data) {
            vm.assignees = (data && data.items) || [];
          })
          .catch(function () {
            vm.assignees = [];
          })
          .finally(function () {
            vm.isLoadingAssignees = false;
          });
      }

      function hoursFromNow(h) {
        return new Date(Date.now() + h * 60 * 60 * 1000);
      }

      function formatDateTimeLocal(d) {
        if (!d) { return ''; }
        var dt = (d instanceof Date) ? d : new Date(d);
        if (isNaN(dt.getTime())) { return ''; }
        var yyyy = dt.getFullYear();
        var mm = pad(dt.getMonth() + 1);
        var dd = pad(dt.getDate());
        var hh = pad(dt.getHours());
        var mi = pad(dt.getMinutes());
        return yyyy + '-' + mm + '-' + dd + 'T' + hh + ':' + mi;
      }

      function toIsoDate(value) {
        if (!value) { return null; }
        var dt = (value instanceof Date) ? value : new Date(value);
        if (isNaN(dt.getTime())) { return value; }
        return dt.toISOString();
      }

      function pad(n) {
        var s = String(n);
        return s.length < 2 ? '0' + s : s;
      }
    }
  ]);
