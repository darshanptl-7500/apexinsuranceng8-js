'use strict';

angular.module('apexApp')
  .service('ApiService', ['$http', '$q', 'ACIP_API', 'ACIP_EVENTS', '$rootScope',
    function ($http, $q, ACIP_API, ACIP_EVENTS, $rootScope) {

      var service = this;

      service.get = function (url, config) {
        return request('GET', url, null, config);
      };

      service.post = function (url, data, config) {
        return request('POST', url, data, config);
      };

      service.put = function (url, data, config) {
        return request('PUT', url, data, config);
      };

      service.patch = function (url, data, config) {
        return request('PATCH', url, data, config);
      };

      service.delete = function (url, config) {
        return request('DELETE', url, null, config);
      };

      service.buildUrl = function (basePath, params) {
        var url = ACIP_API.BASE_URL + basePath;
        if (params) {
          var query = _.map(params, function (val, key) {
            return encodeURIComponent(key) + '=' + encodeURIComponent(val);
          }).join('&');
          if (query) {
            url += (url.indexOf('?') > -1 ? '&' : '?') + query;
          }
        }
        return url;
      };

      function request(method, url, data, config) {
        var opts = angular.extend({
          method: method,
          url: url,
          timeout: ACIP_API.TIMEOUT_MS
        }, config || {});

        if (data !== null && data !== undefined) {
          opts.data = data;
        }

        $rootScope.$broadcast(ACIP_EVENTS.LOADING_START);
        return $http(opts).then(function (response) {
          return response.data;
        }).catch(function (error) {
          // FIXME(2019-05): Error handling is inconsistent across modules
          return $q.reject(normalizeError(error));
        }).finally(function () {
          $rootScope.$broadcast(ACIP_EVENTS.LOADING_END);
        });
      }

      function normalizeError(error) {
        if (error.data && error.data.message) {
          return { status: error.status, message: error.data.message, code: error.data.code };
        }
        return { status: error.status || 0, message: 'An unexpected error occurred.', code: 'UNKNOWN' };
      }
    }
  ]);
