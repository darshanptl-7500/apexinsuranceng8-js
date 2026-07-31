'use strict';

describe('BrokerCommissionCalculatorService', function () {
  var calc;

  beforeEach(module('apexApp'));
  beforeEach(inject(function (BrokerCommissionCalculatorService) {
    calc = BrokerCommissionCalculatorService;
  }));

  it('calculates new business commission with product factor', function () {
    expect(calc.calculateNewBusinessCommission(1000, 0.10, 'GL')).toBe(105);
  });

  it('calculates renewal with loyalty discount after 3 years', function () {
    expect(calc.calculateRenewalCommission(1000, 0.10, 4)).toBe(95);
  });

  it('uses formula A type overrides', function () {
    expect(calc.calculateCommissionFormulaA(1000, 0.12, 'ENDORSE')).toBe(50);
    expect(calc.calculateCommissionFormulaA(1000, 0.12, 'RENEWAL')).toBe(100);
  });
});
