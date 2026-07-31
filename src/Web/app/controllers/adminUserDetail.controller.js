'use strict';

/**
 * Admin user detail — profile, active status, role assignment
 */
angular.module('apexApp')
  .controller('AdminUserDetailController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var userId = parseInt($stateParams.userId, 10);

      vm.user = null;
      vm.allRoles = [];
      vm.selectedRoleIds = {};
      vm.isLoading = true;
      vm.error = null;
      vm.actionError = null;
      vm.actionSuccess = null;
      vm.busy = false;
      vm.savingProfile = false;
      vm.savingRoles = false;
      vm.showEdit = false;
      vm.editForm = {};

      vm.refresh = refresh;
      vm.back = function () { $state.go('app.admin.users'); };
      vm.toggleEdit = toggleEdit;
      vm.saveProfile = saveProfile;
      vm.toggleStatus = toggleStatus;
      vm.saveRoles = saveRoles;

      if (!userId) {
        vm.isLoading = false;
        vm.error = 'Invalid user id.';
      } else {
        refresh();
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        vm.actionError = null;
        return ApiService.get(ACIP_API.BASE_URL + '/browse/admin/users/' + userId)
          .then(function (data) {
            vm.user = data && data.user;
            vm.allRoles = (data && data.allRoles) || [];
            vm.selectedRoleIds = {};
            (vm.allRoles || []).forEach(function (r) {
              vm.selectedRoleIds[r.id] = !!r.assigned;
            });
            if (!vm.user) {
              vm.error = 'User not found.';
            }
          })
          .catch(function (err) {
            vm.user = null;
            vm.error = (err && err.message)
              ? ('Unable to load user — ' + err.message)
              : 'Unable to load user.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function toggleEdit() {
        if (!vm.user) { return; }
        vm.showEdit = !vm.showEdit;
        vm.actionSuccess = null;
        if (vm.showEdit) {
          vm.editForm = {
            firstName: vm.user.firstName || '',
            lastName: vm.user.lastName || '',
            phoneNumber: vm.user.phoneNumber || '',
            department: vm.user.department || '',
            employeeId: vm.user.employeeId || '',
            isActive: !!vm.user.isActive,
            isLocked: !!vm.user.isLocked,
            mustChangePassword: !!vm.user.mustChangePassword
          };
        }
      }

      function saveProfile() {
        if (vm.savingProfile || !vm.user) { return; }
        var firstName = (vm.editForm.firstName || '').trim();
        var lastName = (vm.editForm.lastName || '').trim();
        if (!firstName || !lastName) {
          vm.actionError = 'First name and last name are required.';
          return;
        }
        vm.savingProfile = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.put(ACIP_API.BASE_URL + '/browse/admin/users/' + userId, {
          firstName: firstName,
          lastName: lastName,
          phoneNumber: (vm.editForm.phoneNumber || '').trim() || null,
          department: (vm.editForm.department || '').trim() || null,
          employeeId: (vm.editForm.employeeId || '').trim() || null,
          isActive: !!vm.editForm.isActive,
          isLocked: !!vm.editForm.isLocked,
          mustChangePassword: !!vm.editForm.mustChangePassword
        })
          .then(function () {
            vm.showEdit = false;
            vm.actionSuccess = 'Profile updated.';
            return refresh();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) || 'Unable to update profile.';
          })
          .finally(function () { vm.savingProfile = false; });
      }

      function toggleStatus() {
        if (!vm.user || vm.busy) { return; }
        vm.busy = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.put(ACIP_API.BASE_URL + '/browse/admin/users/' + userId + '/status', {
          isActive: !vm.user.isActive
        })
          .then(function () {
            vm.actionSuccess = vm.user.isActive ? 'User deactivated.' : 'User activated.';
            return refresh();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) || 'Unable to update status.';
          })
          .finally(function () { vm.busy = false; });
      }

      function saveRoles() {
        if (vm.savingRoles || !vm.user) { return; }
        var roleIds = [];
        Object.keys(vm.selectedRoleIds).forEach(function (key) {
          if (vm.selectedRoleIds[key]) {
            roleIds.push(parseInt(key, 10));
          }
        });
        vm.savingRoles = true;
        vm.actionError = null;
        vm.actionSuccess = null;
        ApiService.put(ACIP_API.BASE_URL + '/browse/admin/users/' + userId + '/roles', {
          roleIds: roleIds
        })
          .then(function () {
            vm.actionSuccess = 'Roles updated.';
            return refresh();
          })
          .catch(function (err) {
            vm.actionError = (err && err.message) || 'Unable to update roles.';
          })
          .finally(function () { vm.savingRoles = false; });
      }
    }
  ]);
