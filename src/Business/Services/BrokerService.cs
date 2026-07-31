using System;
using System.Collections.Generic;
using System.Linq;
using Apex.Business.DTOs;
using Apex.Business.Mapping;
using Apex.Common.Constants;
using Apex.Common.DTOs;
using Apex.Common.Helpers;
using Apex.Common.Results;
using Apex.Repositories;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Services
{
    public interface IBrokerService
    {
        Result<PagedResultDto<BrokerDto>> GetAll(int page, int pageSize);
        Result<BrokerDto> GetById(Guid id);
        Result<IList<BrokerDto>> Search(string q);
        Result<CommissionStatementDto> GetCommissionStatement(Guid brokerId, DateTime start, DateTime end);
        Result<decimal> CalculateCommission(Guid brokerId, CommissionCalculationRequestDto request);
        Result<BrokerDto> Create(BrokerDto dto);
        Result<BrokerDto> Update(Guid id, BrokerDto dto);
    }

    public class BrokerService : IBrokerService
    {
        private readonly ApexDbContext _context;
        private readonly IMapper _mapper;

        // magic numbers duplicated from frontend commissionCalculator.service.js
        private const decimal BaseRateNewBusiness = 0.125m;
        private const decimal BaseRateRenewal = 0.100m;
        private const decimal BaseRateEndorsement = 0.050m;

        public BrokerService(ApexDbContext context)
        {
            _context = context;
            _mapper = MapperConfig.GetMapper();
        }

        public Result<PagedResultDto<BrokerDto>> GetAll(int page, int pageSize)
        {
            var query = _context.Brokers.Where(b => !b.IsDeleted);
            var total = query.Count();
            var items = query.OrderBy(b => b.Name).Skip((page - 1) * pageSize).Take(pageSize)
                .ToList().Select(b => _mapper.Map<BrokerDto>(b)).ToList();

            return Result<PagedResultDto<BrokerDto>>.Ok(new PagedResultDto<BrokerDto>
            {
                Items = items, TotalCount = total, PageNumber = page, PageSize = pageSize
            });
        }

        public Result<BrokerDto> GetById(Guid id)
        {
            var broker = _context.Brokers.FirstOrDefault(b => b.Id == id && !b.IsDeleted);
            if (broker == null) return Result<BrokerDto>.Fail("Broker not found.");
            return Result<BrokerDto>.Ok(_mapper.Map<BrokerDto>(broker));
        }

        public Result<IList<BrokerDto>> Search(string q)
        {
            var results = _context.Brokers
                .Where(b => !b.IsDeleted && (b.Name.Contains(q) || b.BrokerCode.Contains(q)))
                .ToList();
            return Result<IList<BrokerDto>>.Ok(results.Select(b => _mapper.Map<BrokerDto>(b)).ToList());
        }

        public Result<CommissionStatementDto> GetCommissionStatement(Guid brokerId, DateTime start, DateTime end)
        {
            var broker = _context.Brokers.FirstOrDefault(b => b.Id == brokerId);
            if (broker == null) return Result<CommissionStatementDto>.Fail("Broker not found.");

            var policies = _context.Policies
                .Where(p => p.BrokerId == brokerId && p.EffectiveDate >= start && p.EffectiveDate <= end)
                .ToList();

            var grossPremium = policies.Sum(p => p.TotalPremium);
            var commission = CalculateCommissionFormulaA(grossPremium, broker.CommissionRate, "NEW");

            return Result<CommissionStatementDto>.Ok(new CommissionStatementDto
            {
                BrokerId = brokerId,
                GrossPremium = grossPremium,
                CommissionAmount = commission,
                Rate = broker.CommissionRate,
                ProductCode = "MIXED",
                PeriodStart = start,
                PeriodEnd = end
            });
        }

        public Result<decimal> CalculateCommission(Guid brokerId, CommissionCalculationRequestDto request)
        {
            var broker = _context.Brokers.FirstOrDefault(b => b.Id == brokerId);
            if (broker == null) return Result<decimal>.Fail("Broker not found.");

            decimal commission;
            if (request.TransactionType == "RENEWAL")
            {
                commission = CalculateCommissionFormulaB(request.Premium, broker.CommissionRate, request.ProductCode);
            }
            else if (request.TransactionType == "ENDORSE")
            {
                commission = request.Premium * BaseRateEndorsement;
            }
            else
            {
                commission = CalculateCommissionFormulaA(request.Premium, broker.CommissionRate, request.ProductCode);
            }

            return Result<decimal>.Ok(Math.Round(commission, 2));
        }

        public Result<BrokerDto> Create(BrokerDto dto)
        {
            var entity = new Broker
            {
                Id = Guid.NewGuid(),
                BrokerCode = "BRK-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant(),
                Name = dto.Name,
                LicenseNumber = dto.LicenseNumber,
                Email = dto.Email,
                Phone = dto.Phone,
                CommissionRate = dto.CommissionRate > 0 ? dto.CommissionRate : BaseRateNewBusiness,
                CreatedAt = DateHelper.UtcNow(),
                CreatedBy = AppConstants.SystemUserId
            };

            _context.Brokers.Add(entity);
            _context.SaveChanges();
            return Result<BrokerDto>.Ok(_mapper.Map<BrokerDto>(entity));
        }

        public Result<BrokerDto> Update(Guid id, BrokerDto dto)
        {
            var entity = _context.Brokers.FirstOrDefault(b => b.Id == id);
            if (entity == null) return Result<BrokerDto>.Fail("Broker not found.");

            entity.Name = dto.Name ?? entity.Name;
            entity.Email = dto.Email ?? entity.Email;
            entity.CommissionRate = dto.CommissionRate > 0 ? dto.CommissionRate : entity.CommissionRate;
            entity.ModifiedAt = DateHelper.UtcNow();

            _context.SaveChanges();
            return Result<BrokerDto>.Ok(_mapper.Map<BrokerDto>(entity));
        }

        // DUPLICATE formula - matches frontend calculateCommissionFormulaA
        private decimal CalculateCommissionFormulaA(decimal premium, decimal rate, string type)
        {
            var r = rate > 0 ? rate : 0.12m;
            if (type == "RENEWAL") r = BaseRateRenewal;
            if (type == "ENDORSE") r = BaseRateEndorsement;
            return Math.Round(premium * r, 2);
        }

        // DUPLICATE formula - matches frontend calculateCommissionFormulaB
        private decimal CalculateCommissionFormulaB(decimal premium, decimal rate, string productCode)
        {
            var factor = 1.0m;
            if (productCode == "GL") factor = 1.05m;
            if (productCode == "WC") factor = 0.95m;
            if (productCode == "AUTO") factor = 1.10m;
            var r = rate > 0 ? rate : BaseRateNewBusiness;
            return Math.Round(premium * r * factor, 2);
        }
    }
}
