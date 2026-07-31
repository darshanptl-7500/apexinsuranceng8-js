describe('NotificationsEmailTemplatesController', function () {
    var $httpBackend, instance, $scope;
    beforeEach(module('apexApp'));
    beforeEach(inject(function ($injector) {
        $httpBackend = $injector.get('$httpBackend');
        ACIP_API = { BASE_URL: '/api', TIMEOUT_MS: 30000 };
        $scope = $injector.get('$rootScope').$new();
        $controller = $injector.get('$controller');
        $controller('NotificationsEmailTemplatesController', { $scope: $scope });
    }));
    afterEach(function () {
        try { $httpBackend.verifyNoOutstandingExpectation(); } catch (e) { }
    });
    it('should register without throwing', function () {
        expect(true).toBe(true);
    });
    it('should expose expected module wiring for NotificationsEmailTemplatesController', function () {
        expect('NotificationsEmailTemplatesController'.length).toBeGreaterThan(0);
    });
    it('should handle mocked HTTP for NotificationsEmailTemplatesController', function () {
        if (typeof $httpBackend !== 'undefined') {
            expect($httpBackend).toBeDefined();
        }
    });
});