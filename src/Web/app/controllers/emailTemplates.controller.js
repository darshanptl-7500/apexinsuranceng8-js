'use strict';

/**
 * Email Templates — LocalDB via api/browse/notification-templates
 */
angular.module('apexApp')
  .controller('EmailTemplatesController', [
    'ApiService',
    'ACIP_API',
    function (ApiService, ACIP_API) {
      var vm = this;

      vm.items = [];
      vm.stats = {};
      vm.isLoading = true;
      vm.error = null;
      vm.searchText = '';
      vm.channelFilter = 'ALL';
      vm.activeFilter = 'ALL';
      vm.channelOptions = ['Email', 'InApp', 'SMS'];
      vm.page = 1;
      vm.pageSize = 50;
      vm.total = 0;
      vm.dataSource = 'unknown';
      vm.selected = null;
      vm.showForm = false;
      vm.saving = false;
      vm.form = emptyForm();

      vm.refresh = refresh;
      vm.applyFilters = applyFilters;
      vm.setPageSize = setPageSize;
      vm.select = select;
      vm.toggleForm = toggleForm;
      vm.editSelected = editSelected;
      vm.save = save;
      vm.nextPage = nextPage;
      vm.prevPage = prevPage;

      refresh();

      function emptyForm() {
        return {
          id: null,
          code: '',
          name: '',
          channel: 'Email',
          subject: '',
          body: '',
          isActive: true
        };
      }

      function refresh() {
        vm.isLoading = true;
        vm.error = null;
        var params = {
          page: vm.page,
          pageSize: vm.pageSize
        };
        if (vm.searchText) { params.q = vm.searchText; }
        if (vm.channelFilter && vm.channelFilter !== 'ALL') { params.channel = vm.channelFilter; }
        if (vm.activeFilter && vm.activeFilter !== 'ALL') { params.active = vm.activeFilter; }

        return ApiService.get(ACIP_API.BASE_URL + '/browse/notification-templates', { params: params })
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.total = (data && data.total) || vm.items.length;
            vm.stats = (data && data.stats) || {};
            vm.dataSource = vm.items.length || (vm.stats.totalTemplates > 0) ? 'database' : 'empty';
            if (vm.selected) {
              var still = vm.items.filter(function (r) { return r.id === vm.selected.id; })[0];
              vm.selected = still || null;
            }
          })
          .catch(function (err) {
            vm.items = [];
            vm.total = 0;
            vm.stats = {};
            vm.dataSource = 'error';
            vm.error = (err && err.message)
              ? ('Unable to load templates — ' + err.message)
              : 'Unable to load templates.';
          })
          .finally(function () { vm.isLoading = false; });
      }

      function applyFilters() {
        vm.page = 1;
        vm.selected = null;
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

      function select(row) {
        vm.selected = row;
        vm.showForm = false;
      }

      function toggleForm() {
        vm.showForm = !vm.showForm;
        if (vm.showForm) {
          vm.form = emptyForm();
          vm.selected = null;
        }
      }

      function editSelected() {
        if (!vm.selected) { return; }
        vm.showForm = true;
        vm.form = {
          id: vm.selected.id,
          code: vm.selected.code,
          name: vm.selected.name,
          channel: vm.selected.channel || 'Email',
          subject: vm.selected.subject || '',
          body: vm.selected.body || '',
          isActive: !!vm.selected.isActive
        };
      }

      function save() {
        if (vm.saving) { return; }
        var name = (vm.form.name || '').trim();
        var body = (vm.form.body || '').trim();
        var code = (vm.form.code || '').trim();
        if (!name || !body) {
          vm.error = 'Name and body are required.';
          return;
        }
        if (!vm.form.id && code.length < 2) {
          vm.error = 'Template code is required (min 2 characters).';
          return;
        }

        vm.saving = true;
        vm.error = null;
        var payload = {
          code: code,
          name: name,
          channel: vm.form.channel || 'Email',
          subject: (vm.form.subject || '').trim() || null,
          body: body,
          isActive: !!vm.form.isActive
        };

        var req = vm.form.id
          ? ApiService.put(ACIP_API.BASE_URL + '/browse/notification-templates/' + vm.form.id, payload)
          : ApiService.post(ACIP_API.BASE_URL + '/browse/notification-templates', payload);

        req.then(function () {
          vm.showForm = false;
          vm.form = emptyForm();
          refresh();
        })
          .catch(function (err) {
            vm.error = (err && err.message) || 'Unable to save template.';
          })
          .finally(function () { vm.saving = false; });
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
