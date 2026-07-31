'use strict';

/**
 * Rating worksheet — manual factors OR commercial pricing engine
 */
angular.module('apexApp')
  .controller('RatingWorksheetController', [
    '$state',
    '$stateParams',
    'ApiService',
    'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      var submissionId = $stateParams.submissionId;

      vm.submissionId = submissionId;
      vm.productId = null;
      vm.productName = null;
      vm.productCode = null;
      vm.factorItems = [];
      vm.rateRows = [];
      vm.useEngine = true;
      vm.form = {
        basePremium: 5000,
        exposureFactor: 1,
        hazardFactor: 1,
        experienceFactor: 1,
        notes: '',
        exposureAmount: 1000000,
        classCode: '',
        territoryCode: 'ALL',
        scheduleMod: 1,
        increasedLimitsFactor: 1
      };
      vm.result = null;
      vm.bindResult = null;
      vm.isLoading = true;
      vm.isSaving = false;
      vm.isBinding = false;
      vm.error = null;
      vm.success = null;
      vm.forceOutsideAuthority = false;

      vm.back = function () {
        if (submissionId) {
          $state.go('app.underwriting.submission', { submissionId: submissionId });
        } else {
          $state.go('app.underwriting.queue');
        }
      };

      vm.openPolicy = function () {
        if (vm.bindResult && vm.bindResult.policyId) {
          $state.go('app.policies.detail', { policyId: vm.bindResult.policyId });
        }
      };

      vm.previewPremium = function () {
        if (vm.useEngine) {
          return null;
        }
        var base = Number(vm.form.basePremium) || 0;
        var exposure = Number(vm.form.exposureFactor) || 1;
        var hazard = Number(vm.form.hazardFactor) || 1;
        var experience = Number(vm.form.experienceFactor) || 1;
        return Math.round(base * exposure * hazard * experience * 100) / 100;
      };

      vm.classOptions = function () {
        var seen = {};
        var list = [];
        (vm.rateRows || []).forEach(function (r) {
          if (r.classCode && !seen[r.classCode]) {
            seen[r.classCode] = true;
            list.push(r.classCode);
          }
        });
        return list;
      };

      vm.territoryOptions = function () {
        var seen = {};
        var list = [];
        (vm.rateRows || []).forEach(function (r) {
          if (!vm.form.classCode || r.classCode === vm.form.classCode) {
            if (r.territoryCode && !seen[r.territoryCode]) {
              seen[r.territoryCode] = true;
              list.push(r.territoryCode);
            }
          }
        });
        if (list.indexOf('ALL') < 0) { list.unshift('ALL'); }
        return list;
      };

      vm.onClassChange = function () {
        var terrs = vm.territoryOptions();
        if (terrs.indexOf(vm.form.territoryCode) < 0) {
          vm.form.territoryCode = terrs[0] || 'ALL';
        }
      };

      vm.applyDefaults = function () {
        loadFactors();
      };

      vm.rate = function () {
        if (!submissionId || vm.isSaving) { return; }
        vm.isSaving = true;
        vm.error = null;
        vm.success = null;
        vm.result = null;
        vm.bindResult = null;

        var payload = {
          notes: vm.form.notes,
          usePricingEngine: !!vm.useEngine
        };

        if (vm.useEngine) {
          payload.exposureAmount = Number(vm.form.exposureAmount);
          payload.classCode = vm.form.classCode || null;
          payload.territoryCode = vm.form.territoryCode || 'ALL';
          payload.experienceFactor = Number(vm.form.experienceFactor);
          payload.scheduleMod = Number(vm.form.scheduleMod);
          payload.hazardFactor = Number(vm.form.hazardFactor);
          payload.increasedLimitsFactor = Number(vm.form.increasedLimitsFactor);
        } else {
          payload.basePremium = Number(vm.form.basePremium);
          payload.exposureFactor = Number(vm.form.exposureFactor);
          payload.hazardFactor = Number(vm.form.hazardFactor);
          payload.experienceFactor = Number(vm.form.experienceFactor);
        }

        ApiService.post(ACIP_API.BASE_URL + '/browse/underwriting/submissions/' + submissionId + '/rate', payload)
          .then(function (data) {
            vm.result = data || null;
            vm.success = data && data.quoteNumber
              ? ('Rated successfully — quote ' + data.quoteNumber + ' created'
                + (data.engineVersion ? (' via ' + data.engineVersion) : '') + '.')
              : 'Rated successfully.';
          })
          .catch(function (err) {
            vm.error = extractError(err) || 'Unable to rate submission.';
          })
          .finally(function () {
            vm.isSaving = false;
          });
      };

      vm.bind = function () {
        if (!vm.result || !vm.result.quoteId || vm.isBinding) { return; }
        vm.isBinding = true;
        vm.error = null;
        ApiService.post(ACIP_API.BASE_URL + '/browse/underwriting/quotes/' + vm.result.quoteId + '/bind', {
          forceOutsideAuthority: !!vm.forceOutsideAuthority
        })
          .then(function (data) {
            vm.bindResult = data || null;
            vm.success = data && data.policyNumber
              ? ('Bound — policy ' + data.policyNumber
                + (data.invoiceNumber ? ('; invoice ' + data.invoiceNumber) : ''))
              : 'Quote bound.';
          })
          .catch(function (err) {
            vm.error = extractError(err) || 'Unable to bind quote.';
          })
          .finally(function () {
            vm.isBinding = false;
          });
      };

      if (!submissionId) {
        vm.error = 'Missing submission id.';
        vm.isLoading = false;
      } else {
        loadFactors();
      }

      function loadFactors() {
        vm.isLoading = true;
        vm.error = null;
        ApiService.get(ACIP_API.BASE_URL + '/browse/underwriting/submissions/' + submissionId + '/rating-factors')
          .then(function (data) {
            vm.productId = data && data.productId;
            vm.productName = data && data.productName;
            vm.productCode = data && data.productCode;
            vm.factorItems = (data && data.items) || [];
            if (data) {
              if (data.basePremium != null) { vm.form.basePremium = Number(data.basePremium); }
              if (data.exposureFactor != null) { vm.form.exposureFactor = Number(data.exposureFactor); }
              if (data.hazardFactor != null) { vm.form.hazardFactor = Number(data.hazardFactor); }
              if (data.experienceFactor != null) { vm.form.experienceFactor = Number(data.experienceFactor); }
            }
            return loadRates();
          })
          .catch(function () {
            vm.factorItems = [];
            return loadRates();
          })
          .finally(function () {
            vm.isLoading = false;
          });
      }

      function loadRates() {
        if (!vm.productId) { return null; }
        return ApiService.get(ACIP_API.BASE_URL + '/browse/underwriting/pricing/rates', {
          params: { productId: vm.productId }
        }).then(function (data) {
          vm.rateRows = (data && data.items) || [];
          var classes = vm.classOptions();
          if (!vm.form.classCode && classes.length) {
            vm.form.classCode = classes[0];
          }
          vm.onClassChange();
        }).catch(function () {
          vm.rateRows = [];
        });
      }

      function extractError(err) {
        if (!err) { return null; }
        if (err.message) { return err.message; }
        if (err.error) { return err.error; }
        if (err.data && err.data.error) { return err.data.error; }
        return null;
      }
    }
  ]);
