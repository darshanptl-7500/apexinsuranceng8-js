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
using AutoMapper;

namespace Apex.Business.Services
{
    public interface IClaimService
    {
        Result<ClaimDto> GetById(Guid id);
        Result<ClaimDto> CreateFnol(FnolRequestDto request);
        Result<ClaimDto> UpdateReserve(ReserveRequestDto request);
        Result<ClaimDto> ProcessPayment(ClaimPaymentRequestDto request);
        Result<IList<ClaimDto>> GetByCustomerId(Guid customerId);
    }

    public class ClaimService : IClaimService
    {
        private readonly IClaimRepository _claimRepository;
        private readonly IPolicyRepository _policyRepository;
        private readonly IMapper _mapper;

        public ClaimService(IClaimRepository claimRepository, IPolicyRepository policyRepository)
        {
            _claimRepository = claimRepository;
            _policyRepository = policyRepository;
            _mapper = MapperConfig.GetMapper();
        }

        public Result<ClaimDto> GetById(Guid id)
        {
            var claim = _claimRepository.GetById(id);
            if (claim == null) return Result<ClaimDto>.Fail("Claim not found.");
            return Result<ClaimDto>.Ok(_mapper.Map<ClaimDto>(claim));
        }

        public Result<ClaimDto> CreateFnol(FnolRequestDto request)
        {
            var policy = _policyRepository.GetById(request.PolicyId);
            if (policy == null) return Result<ClaimDto>.Fail("Policy not found.");

            var claim = new Claim
            {
                Id = Guid.NewGuid(),
                ClaimNumber = "CLM-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant(),
                PolicyId = request.PolicyId,
                CustomerId = policy.CustomerId,
                Status = ClaimStatus.Open,
                DateOfLoss = request.DateOfLoss,
                ReportedDate = DateHelper.UtcNow(),
                Description = request.Description,
                ReserveAmount = request.EstimatedLoss,
                PaidAmount = 0,
                CreatedAt = DateHelper.UtcNow(),
                CreatedBy = AppConstants.SystemUserId
            };

            _claimRepository.Add(claim);
            _claimRepository.SaveChanges();
            return Result<ClaimDto>.Ok(_mapper.Map<ClaimDto>(claim));
        }

        public Result<ClaimDto> UpdateReserve(ReserveRequestDto request)
        {
            var claim = _claimRepository.GetById(request.ClaimId);
            if (claim == null) return Result<ClaimDto>.Fail("Claim not found.");

            claim.ReserveAmount = request.Amount;
            claim.ModifiedAt = DateHelper.UtcNow();
            _claimRepository.Update(claim);
            _claimRepository.SaveChanges();
            return Result<ClaimDto>.Ok(_mapper.Map<ClaimDto>(claim));
        }

        public Result<ClaimDto> ProcessPayment(ClaimPaymentRequestDto request)
        {
            var claim = _claimRepository.GetById(request.ClaimId);
            if (claim == null) return Result<ClaimDto>.Fail("Claim not found.");

            if (request.Amount > claim.ReserveAmount - claim.PaidAmount)
                return Result<ClaimDto>.Fail("Payment exceeds available reserve.");

            claim.PaidAmount += request.Amount;
            claim.ModifiedAt = DateHelper.UtcNow();
            _claimRepository.Update(claim);
            _claimRepository.SaveChanges();
            return Result<ClaimDto>.Ok(_mapper.Map<ClaimDto>(claim));
        }

        public Result<IList<ClaimDto>> GetByCustomerId(Guid customerId)
        {
            var claims = _claimRepository.Find(c => c.CustomerId == customerId && !c.IsDeleted).ToList();
            return Result<IList<ClaimDto>>.Ok(claims.Select(c => _mapper.Map<ClaimDto>(c)).ToList());
        }
    }

    public interface IBillingService
    {
        Result<IList<InvoiceDto>> GetInvoices(Guid? customerId, string status);
        Result<InvoiceDto> GetInvoiceById(Guid id);
        Result<PaymentDto> ProcessPayment(PaymentDto payment);
        Result<RefundDto> ProcessRefund(RefundDto refund);
        Result<object> GetAgingReport();
    }

    public class BillingService : IBillingService
    {
        private readonly ApexDbContext _context;
        private readonly IMapper _mapper;

        // magic aging buckets from 2017 AR report
        private static readonly int[] AgingBuckets = { 30, 60, 90, 120 };

        public BillingService(ApexDbContext context)
        {
            _context = context;
            _mapper = MapperConfig.GetMapper();
        }

        public Result<IList<InvoiceDto>> GetInvoices(Guid? customerId, string status)
        {
            var query = _context.Invoices.Where(i => !i.IsDeleted);
            if (customerId.HasValue) query = query.Where(i => i.CustomerId == customerId.Value);
            if (!string.IsNullOrEmpty(status)) query = query.Where(i => i.Status.ToString() == status);

            var invoices = query.ToList().Select(i =>
            {
                var dto = _mapper.Map<InvoiceDto>(i);
                dto.Amount = i.TotalAmount;
                dto.AmountDue = i.TotalAmount; // FIXME: subtract payments
                dto.InvoiceDate = i.IssueDate;
                dto.AgingDays = (DateHelper.UtcNow() - i.DueDate).Days;
                return dto;
            }).ToList();

            return Result<IList<InvoiceDto>>.Ok(invoices);
        }

        public Result<InvoiceDto> GetInvoiceById(Guid id)
        {
            var invoice = _context.Invoices.FirstOrDefault(i => i.Id == id);
            if (invoice == null) return Result<InvoiceDto>.Fail("Invoice not found.");
            var dto = _mapper.Map<InvoiceDto>(invoice);
            dto.Amount = invoice.TotalAmount;
            dto.AmountDue = invoice.TotalAmount;
            dto.InvoiceDate = invoice.IssueDate;
            dto.AgingDays = (DateHelper.UtcNow() - invoice.DueDate).Days;
            return Result<InvoiceDto>.Ok(dto);
        }

        public Result<PaymentDto> ProcessPayment(PaymentDto payment)
        {
            payment.Id = Guid.NewGuid();
            payment.PaymentNumber = "PAY-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            payment.Status = "COMPLETED";
            payment.PaymentDate = DateHelper.UtcNow();
            return Result<PaymentDto>.Ok(payment);
        }

        public Result<RefundDto> ProcessRefund(RefundDto refund)
        {
            refund.Id = Guid.NewGuid();
            refund.Status = "PENDING";
            refund.RequestedDate = DateHelper.UtcNow();
            return Result<RefundDto>.Ok(refund);
        }

        public Result<object> GetAgingReport()
        {
            var now = DateHelper.UtcNow();
            var invoices = _context.Invoices.Where(i => !i.IsDeleted).ToList();
            var report = new Dictionary<string, decimal>();
            foreach (var bucket in AgingBuckets)
            {
                report["over_" + bucket] = invoices
                    .Where(i => (now - i.DueDate).Days > bucket)
                    .Sum(i => i.TotalAmount);
            }
            return Result<object>.Ok(report);
        }
    }
}
