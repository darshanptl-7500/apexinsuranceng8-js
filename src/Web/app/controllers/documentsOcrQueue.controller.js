'use strict';

/**
 * OCR queue — LocalDB-backed via api/browse/documents/ocr-queue
 * Auto-refreshes while Pending/Processing jobs exist (OCR simulator).
 */
angular.module('apexApp')
  .controller('DocumentsOcrQueueBrowseController', [
    '$scope',
    '$state',
    '$interval',
    'ApiService',
    'ACIP_API',
    function ($scope, $state, $interval, ApiService, ACIP_API) {
      var vm = this;
      var pollHandle = null;

      vm.items = [];
      vm.isLoading = true;
      vm.isProcessing = false;
      vm.error = null;
      vm.dataSource = 'unknown';
      vm.pendingCount = 0;

      vm.refresh = load;
      vm.open = function (documentId) {
        if (documentId) {
          $state.go('app.documents.viewer', { documentId: documentId });
        }
      };
      vm.back = function () {
        $state.go('app.documents.library');
      };

      vm.retry = function (jobId) {
        if (!jobId) { return; }
        vm.error = null;
        return ApiService.post(ACIP_API.BASE_URL + '/browse/documents/ocr-queue/' + jobId + '/retry', {})
          .then(function () { return load(); })
          .catch(function (err) {
            vm.error = (err && err.message) ? err.message : 'Retry failed.';
          });
      };

      vm.processPending = function () {
        vm.isProcessing = true;
        vm.error = null;
        return ApiService.post(ACIP_API.BASE_URL + '/browse/documents/ocr-queue/process-pending', {})
          .then(function () { return load(); })
          .catch(function (err) {
            vm.error = (err && err.message) ? err.message : 'Process pending failed.';
          })
          .finally(function () { vm.isProcessing = false; });
      };

      function hasOpenJobs(items) {
        return (items || []).some(function (row) {
          var s = (row.status || '').toLowerCase();
          return s === 'pending' || s === 'queued' || s === 'processing';
        });
      }

      function countPending(items) {
        return (items || []).filter(function (row) {
          var s = (row.status || '').toLowerCase();
          return s === 'pending' || s === 'queued' || s === 'processing';
        }).length;
      }

      function stopPoll() {
        if (pollHandle) {
          $interval.cancel(pollHandle);
          pollHandle = null;
        }
      }

      function ensurePoll() {
        if (hasOpenJobs(vm.items)) {
          if (!pollHandle) {
            pollHandle = $interval(function () { load(true); }, 2000);
          }
        } else {
          stopPoll();
        }
      }

      function load(silent) {
        if (!silent) {
          vm.isLoading = true;
        }
        vm.error = null;
        return ApiService.get(ACIP_API.BASE_URL + '/browse/documents/ocr-queue')
          .then(function (data) {
            vm.items = (data && data.items) || [];
            vm.pendingCount = countPending(vm.items);
            vm.dataSource = vm.items.length ? 'database' : 'empty';
            ensurePoll();
          })
          .catch(function (err) {
            vm.items = [];
            vm.pendingCount = 0;
            vm.dataSource = 'demo';
            vm.error = (err && err.message) ? err.message : 'Unable to load OCR queue.';
            stopPoll();
          })
          .finally(function () { vm.isLoading = false; });
      }

      load();

      $scope.$on('$destroy', stopPoll);
    }
  ]);
