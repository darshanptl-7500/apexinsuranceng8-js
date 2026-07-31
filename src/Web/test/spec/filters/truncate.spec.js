'use strict';

describe('truncate filter (dedicated)', function () {
  var truncate;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    truncate = $filter('truncate');
  }));

  it('allows custom suffix', function () {
    expect(truncate('abcdef', 3, '…')).toBe('abc…');
  });
});
