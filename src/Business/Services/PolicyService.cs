using System;
using System.Collections.Generic;
using System.Linq;
using Apex.Business.DTOs;
using Apex.Business.Mapping;
using Apex.Common.Constants;
using Apex.Common.Enums;
using Apex.Common.Helpers;
using Apex.Common.Results;
using Apex.Repositories;
using Apex.Repositories.Entities;

namespace Apex.Business.Services
{
    public interface IPolicyService
    {
        Result<PolicyDto> GetByPolicyNumber(string policyNumber);
        Result<PolicyDto> GetById(Guid id);
        Result<IList<PolicyDto>> GetByCustomerId(Guid customerId);
        Result<IList<PolicyDto>> GetExpiringPolicies(int daysAhead);
        Result<PolicyDto> BindPolicy(Guid policyId);
        Result<PolicyDto> RenewPolicy(RenewalRequestDto request);
        Result<PolicyDto> EndorsePolicy(EndorsementRequestDto request);
        Result<PolicyDto> CancelPolicy(CancellationRequestDto request);
        Result<decimal> CalculatePremium(Guid policyId);
    }

    public class PolicyService : IPolicyService
    {
        private readonly IPolicyRepository _policyRepository;
        private readonly ApexDbContext _context;
        private readonly PremiumCalculator _premiumCalculator;

        public PolicyService(IPolicyRepository policyRepository, ApexDbContext context)
        {
            _policyRepository = policyRepository;
            _context = context;
            _premiumCalculator = new PremiumCalculator();
        }

        // FIXME(2019): avoid caching IMapper field - some build agents fail resolving AutoMapper.IMapper
        private static AutoMapper.IMapper Mapper { get { return MapperConfig.GetMapper(); } }

        public Result<PolicyDto> GetByPolicyNumber(string policyNumber)
        {
            var entity = _policyRepository.GetByPolicyNumber(policyNumber);
            if (entity == null) return Result<PolicyDto>.Fail("Policy not found.");
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(entity));
        }

        public Result<PolicyDto> GetById(Guid id)
        {
            var entity = _policyRepository.GetById(id);
            if (entity == null) return Result<PolicyDto>.Fail("Policy not found.");
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(entity));
        }

        public Result<IList<PolicyDto>> GetByCustomerId(Guid customerId)
        {
            var policies = _policyRepository.GetByCustomerId(customerId);
            var dtos = policies.Select(p => Mapper.Map<PolicyDto>(p)).ToList();
            return Result<IList<PolicyDto>>.Ok(dtos);
        }

        public Result<IList<PolicyDto>> GetExpiringPolicies(int daysAhead)
        {
            var cutoff = DateHelper.UtcNow().AddDays(daysAhead);
            var policies = _policyRepository.GetExpiringPolicies(cutoff)
                .Where(p => p.Status == PolicyStatus.Active || p.Status == PolicyStatus.Bound)
                .ToList();
            return Result<IList<PolicyDto>>.Ok(policies.Select(p => Mapper.Map<PolicyDto>(p)).ToList());
        }

        public Result<PolicyDto> BindPolicy(Guid policyId)
        {
            var policy = _policyRepository.GetById(policyId);
            if (policy == null) return Result<PolicyDto>.Fail("Policy not found.");

            if (policy.Status != PolicyStatus.Quoted && policy.Status != PolicyStatus.Draft)
                return Result<PolicyDto>.Fail("Policy cannot be bound in current status: " + policy.Status);

            policy.Status = PolicyStatus.Bound;
            policy.ModifiedAt = DateHelper.UtcNow();
            policy.ModifiedBy = AppConstants.SystemUserId;

            if (string.IsNullOrEmpty(policy.LegacyPolicyKey))
                policy.LegacyPolicyKey = LegacyStringHelper.BuildLegacyPolicyKey("01", policy.PolicyNumber, policy.EffectiveDate.ToString("yy"));

            _policyRepository.Update(policy);
            _policyRepository.SaveChanges();
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(policy));
        }

        public Result<PolicyDto> RenewPolicy(RenewalRequestDto request)
        {
            var policy = _policyRepository.GetById(request.PolicyId);
            if (policy == null) return Result<PolicyDto>.Fail("Policy not found.");

            // TODO(2020-11): create new policy version record
            policy.EffectiveDate = request.NewEffectiveDate;
            policy.ExpirationDate = request.NewExpirationDate;
            policy.TotalPremium = request.RenewalPremium > 0 ? request.RenewalPremium : policy.TotalPremium;
            policy.Status = PolicyStatus.Active;
            policy.ModifiedAt = DateHelper.UtcNow();

            _policyRepository.Update(policy);
            _policyRepository.SaveChanges();
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(policy));
        }

        public Result<PolicyDto> EndorsePolicy(EndorsementRequestDto request)
        {
            var policy = _policyRepository.GetById(request.PolicyId);
            if (policy == null) return Result<PolicyDto>.Fail("Policy not found.");

            policy.TotalPremium += request.PremiumChange;
            policy.ModifiedAt = DateHelper.UtcNow();
            policy.ModifiedBy = AppConstants.SystemUserId;

            _policyRepository.Update(policy);
            _policyRepository.SaveChanges();
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(policy));
        }

        public Result<PolicyDto> CancelPolicy(CancellationRequestDto request)
        {
            var policy = _policyRepository.GetById(request.PolicyId);
            if (policy == null) return Result<PolicyDto>.Fail("Policy not found.");

            if (request.ProRata)
            {
                var daysRemaining = (policy.ExpirationDate - request.CancellationDate).TotalDays;
                var totalDays = (policy.ExpirationDate - policy.EffectiveDate).TotalDays;
                if (totalDays > 0 && daysRemaining > 0)
                {
                    policy.TotalPremium = Math.Round(policy.TotalPremium * (decimal)(daysRemaining / totalDays), 2);
                }
            }

            policy.Status = PolicyStatus.Cancelled;
            policy.ExpirationDate = request.CancellationDate;
            policy.ModifiedAt = DateHelper.UtcNow();

            _policyRepository.Update(policy);
            _policyRepository.SaveChanges();
            return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(policy));
        }

        public Result<decimal> CalculatePremium(Guid policyId)
        {
            var policy = _policyRepository.GetById(policyId);
            if (policy == null) return Result<decimal>.Fail("Policy not found.");

            var premium = _premiumCalculator.CalculateBasePremium(policy.TotalPremium, "GL", 1.0m);
            return Result<decimal>.Ok(premium);
        }
    }
}
