'use strict';

describe('policyStatus filter (dedicated)', function () {
  var policyStatus;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    policyStatus = $filter('policyStatus');
  }));

  it('returns label for PENDING and RENEWAL', function () {
    expect(policyStatus('PENDING')).toBe('Pending');
    expect(policyStatus('RENEWAL')).toBe('Renewal Pending');
  });

  it('falls back for unknown codes', function () {
    expect(policyStatus('WEIRD')).toBe('WEIRD');
    expect(policyStatus('WEIRD', 'class')).toBe('label-default');
  });
});
