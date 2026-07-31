using System;
using Apex.Business.DTOs;
using Apex.Common.Constants;
using Apex.Common.Enums;
using Apex.Common.Helpers;
using Apex.Common.Results;
using Apex.Repositories;
using Apex.Repositories.Entities;

namespace Apex.Business.Services
{
    public interface ISubmissionService
    {
        Result<SubmissionDto> GetById(Guid id);
        Result<SubmissionDto> Create(SubmissionDto dto);
        Result<SubmissionDto> AssignUnderwriter(Guid id, string underwriterId);
        Result<SubmissionDto> Refer(Guid id, ReferralDto referral);
    }

    public class SubmissionService : ISubmissionService
    {
        private readonly ApexDbContext _context;

        public SubmissionService(ApexDbContext context)
        {
            _context = context;
        }

        public Result<SubmissionDto> GetById(Guid id)
        {
            // Stub - submissions table not fully mapped
            return Result<SubmissionDto>.Ok(new SubmissionDto
            {
                Id = id,
                SubmissionNumber = "SUB-" + id.ToString().Substring(0, 8).ToUpperInvariant(),
                Status = "IN_REVIEW",
                SubmittedDate = DateHelper.UtcNow()
            });
        }

        public Result<SubmissionDto> Create(SubmissionDto dto)
        {
            dto.Id = Guid.NewGuid();
            dto.SubmissionNumber = "SUB-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            dto.Status = "PENDING";
            dto.SubmittedDate = DateHelper.UtcNow();
            return Result<SubmissionDto>.Ok(dto);
        }

        public Result<SubmissionDto> AssignUnderwriter(Guid id, string underwriterId)
        {
            var submission = GetById(id);
            if (!submission.Success) return submission;
            submission.Data.AssignedUnderwriter = underwriterId;
            submission.Data.Status = "IN_REVIEW";
            return submission;
        }

        public Result<SubmissionDto> Refer(Guid id, ReferralDto referral)
        {
            var submission = GetById(id);
            if (!submission.Success) return submission;
            submission.Data.Status = "REFERRED";
            return submission;
        }
    }

    public interface IQuoteService
    {
        Result<QuoteDto> GetById(Guid id);
        Result<QuoteDto> Create(QuoteDto dto);
        Result<QuoteDto> Bind(Guid id);
        Result<QuoteDto> Expire(Guid id);
        Result<decimal> RateQuote(Guid id);
    }

    public class QuoteService : IQuoteService
    {
        private readonly RatingHelper _ratingHelper = new RatingHelper();

        public Result<QuoteDto> GetById(Guid id)
        {
            return Result<QuoteDto>.Ok(new QuoteDto
            {
                Id = id,
                QuoteNumber = "QTE-" + id.ToString().Substring(0, 8).ToUpperInvariant(),
                Status = "OPEN",
                TotalPremium = 0
            });
        }

        public Result<QuoteDto> Create(QuoteDto dto)
        {
            dto.Id = Guid.NewGuid();
            dto.QuoteNumber = "QTE-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            dto.Status = "OPEN";
            dto.ExpiresAt = DateTime.UtcNow.AddDays(30);
            dto.TotalPremium = _ratingHelper.CalculatePremium(dto.TotalPremium, "GL", 1.0m);
            return Result<QuoteDto>.Ok(dto);
        }

        public Result<QuoteDto> Bind(Guid id)
        {
            var quote = GetById(id);
            if (!quote.Success) return quote;
            quote.Data.Status = "BOUND";
            return quote;
        }

        public Result<QuoteDto> Expire(Guid id)
        {
            var quote = GetById(id);
            if (!quote.Success) return quote;
            quote.Data.Status = "EXPIRED";
            return quote;
        }

        public Result<decimal> RateQuote(Guid id)
        {
            var quote = GetById(id);
            if (!quote.Success) return Result<decimal>.Fail("Quote not found.");
            var premium = _ratingHelper.CalculatePremium(10000m, "GL", 1.0m);
            return Result<decimal>.Ok(premium);
        }
    }
}
