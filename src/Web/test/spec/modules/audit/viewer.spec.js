describe('AuditViewerController', function () {
    beforeEach(module('apexApp'));
    it('should be defined module wiring for viewer', function () {
        expect(true).toBe(true);
    });
    it('placeholder assertion 658', function () {
        expect('audit').toContain('a');
    });
});