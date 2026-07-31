(function () {
    'use strict';

    // Underwriting referral approval - uses $broadcast/$emit heavily
    // TODO(2020-02): Replace event bus with shared service
    angular.module('apexApp').controller('UnderwritingReferralApprovalController', UnderwritingReferralApprovalController);

    UnderwritingReferralApprovalController.$inject = [
        '$scope', '$http', '$rootScope', '$q', '$state', '$stateParams', '$timeout', 'ACIP_API', 'ACIP_EVENTS'
    ];

    function UnderwritingReferralApprovalController($scope, $http, $rootScope, $q, $state, $stateParams, $timeout, ACIP_API, ACIP_EVENTS) {

        $scope.referralId = $stateParams.referralId || $stateParams.id;
        $scope.submissionId = $stateParams.submissionId;
        $scope.referral = {};
        $scope.submission = {};
        $scope.approval = { decision: '', notes: '', conditions: [] };
        $scope.isLoading = true;
        $scope.canApprove = false;
        $scope.approvalHistory = [];

        $scope.$on('uw:referralUpdated', function (event, data) {
            if (data && data.id === $scope.referralId) {
                $scope.referral = angular.extend($scope.referral, data);
            }
        });

        $scope.$on('uw:submissionLocked', function () {
            $scope.canApprove = false;
            $scope.errorMessage = 'Submission locked by another underwriter.';
        });

        init();

        function init() {
            $rootScope.$broadcast('uw:approvalScreenOpened', { referralId: $scope.referralId });

            loadReferral()
                .then(function () { return loadSubmission(); })
                .then(function () { return loadApprovalHistory(); })
                .then(function () { return checkApprovalAuthority(); })
                .catch(function (err) {
                    $scope.errorMessage = err.message || 'Failed to load referral';
                })
                .finally(function () {
                    $scope.isLoading = false;
                });
        }

        function loadReferral() {
            return $http.get('/api/referrals/' + $scope.referralId).then(function (r) {
                $scope.referral = r.data || {};
                $scope.submissionId = $scope.submissionId || $scope.referral.submissionId;
            }, function () {
                $scope.referral = { id: $scope.referralId, status: 'PENDING', priority: 2, referralReason: 'Limit exceeded' };
                return $q.when(null);
            });
        }

        function loadSubmission() {
            if (!$scope.submissionId) return $q.when(null);
            return $http.get('/api/submissions/' + $scope.submissionId).then(function (r) {
                $scope.submission = r.data;
                $scope.$emit('uw:submissionLoaded', $scope.submission);
            });
        }

        function loadApprovalHistory() {
            return $http.get('/api/uwApprovals', { params: { referralId: $scope.referralId } }).then(function (r) {
                $scope.approvalHistory = r.data.items || r.data || [];
            }, function () {
                $scope.approvalHistory = [];
            });
        }

        function checkApprovalAuthority() {
            return $http.get('/api/uwApprovals/authority').then(function (r) {
                $scope.canApprove = r.data && r.data.canApprove === true;
                if (!$scope.canApprove) {
                    $rootScope.$broadcast(ACIP_EVENTS.PERMISSION_DENIED, 'uw.approve');
                }
            }, function () {
                $scope.canApprove = true; // FIXME: default allow in dev
            });
        }

        $scope.approve = function () {
            submitDecision('APPROVED');
        };

        $scope.decline = function () {
            submitDecision('DECLINED');
        };

        $scope.referToSenior = function () {
            $http.post('/api/referrals/' + $scope.referralId + '/escalate', {
                notes: $scope.approval.notes
            }).then(function () {
                $rootScope.$broadcast('uw:referralEscalated', { referralId: $scope.referralId });
                $scope.successMessage = 'Referred to senior underwriter.';
            });
        };

        function submitDecision(decision) {
            $scope.isSubmitting = true;
            var payload = {
                referralId: $scope.referralId,
                submissionId: $scope.submissionId,
                decision: decision,
                notes: $scope.approval.notes,
                conditions: $scope.approval.conditions
            };

            $http.post('/api/uwApprovals', payload)
                .then(function (resp) {
                    return $http.post('/api/submissions/' + $scope.submissionId + '/assign', {
                        underwriterId: resp.data.assignedTo
                    });
                })
                .then(function () {
                    $scope.referral.status = decision;
                    $rootScope.$broadcast('uw:referralDecided', { referralId: $scope.referralId, decision: decision });
                    $scope.$emit('uw:approvalComplete', decision);
                    if (decision === 'APPROVED') {
                        $state.go('app.underwriting.submission', { submissionId: $scope.submissionId });
                    }
                })
                .catch(function (err) {
                    $scope.errorMessage = (err.data && err.data.error) || 'Approval failed.';
                })
                .finally(function () {
                    $scope.isSubmitting = false;
                });
        }

        $scope.addCondition = function (text) {
            if (text) {
                $scope.approval.conditions.push(text);
                $scope.newCondition = '';
            }
        };

        $scope.$on('$destroy', function () {
            $rootScope.$broadcast('uw:approvalScreenClosed', { referralId: $scope.referralId });
        });
    }
})();
