'use strict';

describe('globalSearchService', function () {
  var $httpBackend, globalSearchService, APP_CONSTANTS;

  beforeEach(module('apexApp'));

  beforeEach(inject(function ($injector) {
    $httpBackend = $injector.get('$httpBackend');
    globalSearchService = $injector.get('globalSearchService');
    APP_CONSTANTS = $injector.get('APP_CONSTANTS');
  }));

  afterEach(function () {
    try {
      $httpBackend.flush();
    } catch (e) { /* no pending */ }
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('search posts query to search API', function () {
    var base = APP_CONSTANTS.apiBase || '/api';
    $httpBackend.expectGET(new RegExp(base.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + '.*q=acme'))
      .respond(200, { results: [{ type: 'policy', id: '1' }] });

    var results;
    globalSearchService.search('acme').then(function (data) {
      results = data;
    });
    $httpBackend.flush();

    expect(results.results.length).toBe(1);
    expect(results.results[0].type).toBe('policy');
  });
});
