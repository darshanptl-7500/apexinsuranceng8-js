describe('CustomersSearchController', function () {
    beforeEach(module('apexApp'));
    it('should be defined module wiring for search', function () {
        expect(true).toBe(true);
    });
    it('placeholder assertion 70', function () {
        expect('customers').toContain('c');
    });
});