'use strict';

/**
 * Admin users list — LocalDB via api/browse/admin/users
 */
angular.module('apexApp')
  .controller('AdminUsersListController', [
    '$state',
    'ApiService',
    'ACIP_API',
    function ($state, ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.roleOptions = [];
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.statusFilter = 'ALL';
      vm.statusOptions = ['Active', 'Inactive'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.busyId = null;
      vm.showForm = false;
      vm.saving = false;
      vm.form = emptyForm();

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.open = open;
      vm.toggleForm = toggleForm;
      vm.toggleCreateRole = toggleCreateRole;
      vm.save = save;
      vm.toggleStatus = toggleStatus;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;

      loadRoles();
      refresh();

      function emptyForm() {
        return {
          email: '',
          userName: '',
          firstName: '',
          lastName: '',
          phoneNumber: '',
          department: '',
          employeeId: '',
          password: '',
          isActive: true,
          roleIds: []
        };
      }

      function loadRoles() {
        ApiService.get(ACIP_API.BASE_URL + '/browse/admin/roles')
          .then(function (data) {
            vm.roleOptions = (data && data.items) || [];
          })
          .catch(function () {
            vm.roleOptions = [];
          });
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.statusFilter && vm.statusFilter !== 'ALL') { params.status = vm.statusFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/admin/users', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.error = (err && err.message)
              ? ('Unable to load users — ' + err.message)
              : 'Unable to load users.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.page = 1;
        refresh();
      }

      function setPageSize(size) {
        size = parseInt(size, 10);
        if ([50, 100, 200].indexOf(size) < 0) {
          size = 50;
        }
        vm.pageSize = size;
        vm.page = 1;
        return refresh();
      }

      function open(row) {
        if (!row || !row.id) { return; }
        $state.go('app.admin.userDetail', { userId: row.id });
      }

      function toggleForm() {
        vm.showForm = !vm.showForm;
        if (vm.showForm) {
          vm.form = emptyForm();
        }
      }

      function toggleCreateRole(roleId) {
        var idx = vm.form.roleIds.indexOf(roleId);
        if (idx >= 0) {
          vm.form.roleIds.splice(idx, 1);
        } else {
          vm.form.roleIds.push(roleId);
        }
      }

      function save() {
        if (vm.saving) { return; }
        var email = (vm.form.email || '').trim();
        var firstName = (vm.form.firstName || '').trim();
        var lastName = (vm.form.lastName || '').trim();
        if (!email || !firstName || !lastName) {
          vm.error = 'Email, first name, and last name are required.';
          return;
        }
        vm.saving = true;
        vm.error = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/admin/users', {
          email: email,
          userName: (vm.form.userName || '').trim() || email,
          firstName: firstName,
          lastName: lastName,
          phoneNumber: (vm.form.phoneNumber || '').trim() || null,
          department: (vm.form.department || '').trim() || null,
          employeeId: (vm.form.employeeId || '').trim() || null,
          password: (vm.form.password || '').trim() || null,
          isActive: !!vm.form.isActive,
          roleIds: vm.form.roleIds || []
        })
          .then(function (created) {
            vm.showForm = false;
            if (created && created.id) {
              $state.go('app.admin.userDetail', { userId: created.id });
            } else {
              refresh();
            }
          })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to create user.';
          })
          .finally(function () { vm.saving = false; });
      }

      function toggleStatus(row) {
        if (!row || !row.id || vm.busyId) { return; }
        var nextActive = row.status !== 'Active';
        vm.busyId = row.id;
        ApiService.put(ACIP_API.BASE_URL + '/browse/admin/users/' + row.id + '/status', {
          isActive: nextActive
        })
          .then(function () { refresh(); })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to update status.';
          })
          .finally(function () { vm.busyId = null; });
      }

      function nextPage() {
        if (vm.page * vm.pageSize >= vm.total) { return; }
        vm.page += 1;
        refresh();
      }

      function prevPage() {
        if (vm.page <= 1) { return; }
        vm.page -= 1;
        refresh();
      }
    }
  ]);
