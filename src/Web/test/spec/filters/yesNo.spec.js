'use strict';

describe('yesNo filter (dedicated)', function () {
  var yesNo;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    yesNo = $filter('yesNo');
  }));

  it('treats truthy numbers as Yes', function () {
    expect(yesNo(1)).toBe('Yes');
    expect(yesNo(0)).toBe('No');
  });
});
