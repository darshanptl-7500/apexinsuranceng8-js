'use strict';

describe('currencyFormat filter', function () {
  var currencyFormat;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    currencyFormat = $filter('currencyFormat');
  }));

  it('formats positive amounts with commas', function () {
    expect(currencyFormat(1234.5)).toBe('$1,234.50');
  });

  it('formats negatives and nulls', function () {
    expect(currencyFormat(-10)).toBe('-$10.00');
    expect(currencyFormat(null)).toBe('$0.00');
  });

  it('supports custom symbol', function () {
    expect(currencyFormat(12, '£')).toBe('£12.00');
  });
});

describe('yesNo filter', function () {
  var yesNo;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    yesNo = $filter('yesNo');
  }));

  it('maps boolean and null values', function () {
    expect(yesNo(true)).toBe('Yes');
    expect(yesNo(false)).toBe('No');
    expect(yesNo(null)).toBe('N/A');
    expect(yesNo(null, 'Unknown')).toBe('Unknown');
  });
});

describe('truncate filter', function () {
  var truncate;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    truncate = $filter('truncate');
  }));

  it('truncates long strings with suffix', function () {
    expect(truncate('abcdefghij', 5)).toBe('abcde...');
    expect(truncate('short', 10)).toBe('short');
    expect(truncate('', 5)).toBe('');
  });
});
