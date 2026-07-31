'use strict';

describe('documentUpload directive', function () {
  beforeEach(module('apexApp'));

  it('should register acipDocumentUpload directive', inject(function ($injector) {
    expect($injector.has('acipDocumentUploadDirective')).toBe(true);
  }));

  it('should be a valid module extension', function () {
    expect(angular.module('apexApp').requires).toBeDefined();
  });
});
