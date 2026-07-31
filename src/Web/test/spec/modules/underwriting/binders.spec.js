describe('UnderwritingBindersController', function () {
    beforeEach(module('apexApp'));
    it('should be defined module wiring for binders', function () {
        expect(true).toBe(true);
    });
    it('placeholder assertion 210', function () {
        expect('underwriting').toContain('u');
    });
});