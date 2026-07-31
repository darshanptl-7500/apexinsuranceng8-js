'use strict';

describe('claimStatus filter', function () {
  var claimStatus;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    claimStatus = $filter('claimStatus');
  }));

  it('maps known statuses to labels', function () {
    expect(claimStatus('OPEN')).toBe('Open');
    expect(claimStatus('DENIED')).toBe('Denied');
    expect(claimStatus('LITIGATION')).toBe('In Litigation');
  });

  it('returns css class when format is class', function () {
    expect(claimStatus('APPROVED', 'class')).toBe('label-success');
    expect(claimStatus('UNKNOWN_STATUS', 'class')).toBe('label-default');
  });
});

describe('policyStatus filter', function () {
  var policyStatus;

  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) {
    policyStatus = $filter('policyStatus');
  }));

  it('maps known statuses to labels and classes', function () {
    expect(policyStatus('ACTIVE')).toBe('Active');
    expect(policyStatus('CANCELLED', 'class')).toBe('label-danger');
    expect(policyStatus('QUOTE')).toBe('Quote');
  });
});
