using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Http;
using Apex.Business.Services;
using Newtonsoft.Json;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Underwriting workbench: submission detail, risks, assessments, referrals, rating, authority.
    /// </summary>
    [RoutePrefix("api/browse/underwriting")]
    public class UnderwritingWorkbenchController : ApiController
    {
        [HttpGet]
        [Route("submissions/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetSubmission(int id)
        {
            if (id <= 0) return BadRequest("Invalid submission id.");
            try
            {
                using (var conn = OpenConnection())
                {
                    object submission = null;
                    using (var cmd = new SqlCommand(@"
SELECT s.SubmissionId, s.SubmissionNumber, s.StatusCode, s.ReceivedDate, s.TargetEffectiveDate,
       s.CustomerId, c.LegalName, c.CustomerNumber,
       s.BrokerId, ISNULL(b.LegalName, N'—') AS BrokerName,
       s.ProductId, pr.ProductCode, pr.ProductName,
       s.UnderwriterId, ISNULL(u.DisplayName, N'Unassigned') AS UnderwriterName
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
INNER JOIN dbo.Products pr ON pr.ProductId = s.ProductId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
LEFT JOIN dbo.Users u ON u.UserId = s.UnderwriterId
WHERE s.SubmissionId = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            submission = new
                            {
                                id = r.GetInt32(0),
                                submissionNumber = r.GetString(1),
                                status = r.GetString(2),
                                receivedDate = r.GetDateTime(3),
                                targetEffectiveDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                                customerId = r.GetInt32(5),
                                customerName = r.GetString(6),
                                customerNumber = r.GetString(7),
                                brokerId = r.IsDBNull(8) ? (int?)null : r.GetInt32(8),
                                brokerName = r.GetString(9),
                                productId = r.GetInt32(10),
                                productCode = r.GetString(11),
                                productName = r.GetString(12),
                                underwriterId = r.IsDBNull(13) ? (int?)null : r.GetInt32(13),
                                underwriterName = r.GetString(14)
                            };
                        }
                    }

                    var risks = LoadRisks(conn, id);
                    var assessments = LoadAssessments(conn, id);
                    var referrals = LoadReferrals(conn, id);
                    var notes = risks.Where(x =>
                    {
                        dynamic d = x;
                        return string.Equals((string)d.riskType, "Note", StringComparison.OrdinalIgnoreCase)
                            || string.Equals((string)d.riskType, "Questionnaire", StringComparison.OrdinalIgnoreCase);
                    }).ToList();
                    var questionnaire = risks.Where(x =>
                    {
                        dynamic d = x;
                        return string.Equals((string)d.riskType, "Questionnaire", StringComparison.OrdinalIgnoreCase);
                    }).ToList();

                    decimal? riskScore = null;
                    if (assessments.Count > 0)
                    {
                        riskScore = assessments
                            .Select(a => { dynamic d = a; return (decimal?)d.score; })
                            .Where(s => s.HasValue)
                            .DefaultIfEmpty(null)
                            .Average();
                    }

                    var quotes = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP 20 q.QuoteId, q.QuoteNumber, q.StatusCode, q.QuotedPremium, q.EffectiveDate, q.CreatedDate
FROM dbo.Quotes q
WHERE q.CustomerId = (SELECT CustomerId FROM dbo.Submissions WHERE SubmissionId=@id)
  AND q.ProductId = (SELECT ProductId FROM dbo.Submissions WHERE SubmissionId=@id)
ORDER BY q.CreatedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                quotes.Add(new
                                {
                                    id = r.GetInt32(0),
                                    quoteNumber = r.GetString(1),
                                    status = r.GetString(2),
                                    quotedPremium = r.GetDecimal(3),
                                    effectiveDate = r.GetDateTime(4),
                                    createdDate = r.GetDateTime(5)
                                });
                            }
                        }
                    }

                    return Ok(new
                    {
                        submission,
                        risks,
                        questionnaire,
                        notes,
                        assessments,
                        referrals,
                        quotes,
                        riskScore,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class RiskItemRequest
        {
            public string RiskTypeCode { get; set; }
            public string RiskDescription { get; set; }
            public string LocationAddress { get; set; }
            public string StateCode { get; set; }
            public decimal? ExposureAmount { get; set; }
        }

        [HttpPost]
        [Route("submissions/{id:int}/risks")]
        [AllowAnonymous]
        public IHttpActionResult AddRisk(int id, [FromBody] RiskItemRequest request)
        {
            request = request ?? new RiskItemRequest();
            if (string.IsNullOrWhiteSpace(request.RiskDescription))
                return BadRequest("Risk description is required.");
            var type = string.IsNullOrWhiteSpace(request.RiskTypeCode) ? "General" : request.RiskTypeCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!SubmissionExists(conn, id)) return NotFound();
                    int riskId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Risks (SubmissionId, RiskDescription, RiskTypeCode, LocationAddress, StateCode, ExposureAmount, CreatedDate)
VALUES (@sid, @desc, @type, @loc, @state, @exp, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", id);
                        cmd.Parameters.AddWithValue("@desc", Truncate(request.RiskDescription.Trim(), 500));
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@loc", NullIfEmpty(request.LocationAddress));
                        cmd.Parameters.AddWithValue("@state", NullIfEmpty(request.StateCode));
                        cmd.Parameters.AddWithValue("@exp", request.ExposureAmount.HasValue ? (object)request.ExposureAmount.Value : DBNull.Value);
                        riskId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    return Ok(new { id = riskId, submissionId = id, riskType = type });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class AssessmentRequest
        {
            public int? RiskId { get; set; }
            public string AssessmentTypeCode { get; set; }
            public decimal? Score { get; set; }
            public string RatingCode { get; set; }
            public string AssessmentNotes { get; set; }
        }

        [HttpPost]
        [Route("submissions/{id:int}/assessments")]
        [AllowAnonymous]
        public IHttpActionResult AddAssessment(int id, [FromBody] AssessmentRequest request)
        {
            request = request ?? new AssessmentRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!SubmissionExists(conn, id)) return NotFound();
                    int riskId = request.RiskId.GetValueOrDefault(0);
                    if (riskId <= 0)
                    {
                        using (var find = new SqlCommand(
                            "SELECT TOP 1 RiskId FROM dbo.Risks WHERE SubmissionId=@id ORDER BY RiskId;", conn))
                        {
                            find.Parameters.AddWithValue("@id", id);
                            var o = find.ExecuteScalar();
                            if (o == null || o == DBNull.Value)
                            {
                                using (var create = new SqlCommand(@"
INSERT INTO dbo.Risks (SubmissionId, RiskDescription, RiskTypeCode, CreatedDate)
VALUES (@id, N'Primary risk', N'General', SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                                {
                                    create.Parameters.AddWithValue("@id", id);
                                    riskId = Convert.ToInt32(create.ExecuteScalar());
                                }
                            }
                            else riskId = Convert.ToInt32(o);
                        }
                    }

                    var type = string.IsNullOrWhiteSpace(request.AssessmentTypeCode) ? "Manual" : request.AssessmentTypeCode.Trim();
                    int assessmentId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.RiskAssessments
(RiskId, AssessmentTypeCode, Score, RatingCode, AssessmentNotes, AssessedBy, AssessmentDate)
VALUES (@riskId, @type, @score, @rating, @notes, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@riskId", riskId);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@score", request.Score.HasValue ? (object)request.Score.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@rating", NullIfEmpty(request.RatingCode));
                        cmd.Parameters.AddWithValue("@notes",
                            string.IsNullOrWhiteSpace(request.AssessmentNotes) ? (object)DBNull.Value : request.AssessmentNotes.Trim());
                        assessmentId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    return Ok(new { id = assessmentId, riskId, score = request.Score, ratingCode = request.RatingCode });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class ReferralRequest
        {
            public string ReferralReasonCode { get; set; }
            public string PriorityCode { get; set; }
            public string ReferralNotes { get; set; }
            public int? AssignedTo { get; set; }
        }

        [HttpPost]
        [Route("submissions/{id:int}/referrals")]
        [AllowAnonymous]
        public IHttpActionResult CreateReferral(int id, [FromBody] ReferralRequest request)
        {
            request = request ?? new ReferralRequest();
            var reason = string.IsNullOrWhiteSpace(request.ReferralReasonCode) ? "Authority" : request.ReferralReasonCode.Trim();
            var priority = string.IsNullOrWhiteSpace(request.PriorityCode) ? "Medium" : request.PriorityCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!SubmissionExists(conn, id)) return NotFound();
                    int referralId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.UnderwritingReferrals
(SubmissionId, ReferralReasonCode, PriorityCode, StatusCode, AssignedTo, ReferralNotes, CreatedDate)
VALUES (@sid, @reason, @priority, N'PENDING', @assignee, @notes, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", id);
                        cmd.Parameters.AddWithValue("@reason", reason);
                        cmd.Parameters.AddWithValue("@priority", priority);
                        cmd.Parameters.AddWithValue("@assignee",
                            request.AssignedTo.HasValue && request.AssignedTo.Value > 0 ? (object)request.AssignedTo.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@notes",
                            string.IsNullOrWhiteSpace(request.ReferralNotes) ? (object)DBNull.Value : request.ReferralNotes.Trim());
                        referralId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using (var upd = new SqlCommand(
                        "UPDATE dbo.Submissions SET StatusCode=N'REFERRED' WHERE SubmissionId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                    return Ok(new { id = referralId, submissionId = id, status = "PENDING" });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class ReferralDecisionRequest
        {
            public string Decision { get; set; }
            public string Notes { get; set; }
        }

        [HttpPost]
        [Route("referrals/{id:int}/decide")]
        [AllowAnonymous]
        public IHttpActionResult DecideReferral(int id, [FromBody] ReferralDecisionRequest request)
        {
            request = request ?? new ReferralDecisionRequest();
            var decision = (request.Decision ?? "").Trim().ToUpperInvariant();
            if (decision != "APPROVED" && decision != "DECLINED")
                return BadRequest("Decision must be APPROVED or DECLINED.");
            try
            {
                using (var conn = OpenConnection())
                {
                    int submissionId = 0;
                    decimal? estimatedPremium = null;
                    int? productId = null;
                    using (var lookup = new SqlCommand(@"
SELECT r.SubmissionId, s.ProductId,
       (SELECT TOP 1 ExposureAmount FROM dbo.Risks WHERE SubmissionId=s.SubmissionId AND ExposureAmount IS NOT NULL)
FROM dbo.UnderwritingReferrals r
INNER JOIN dbo.Submissions s ON s.SubmissionId = r.SubmissionId
WHERE r.ReferralId=@id;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", id);
                        using (var r = lookup.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            submissionId = r.GetInt32(0);
                            productId = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                            estimatedPremium = r.IsDBNull(2) ? (decimal?)null : r.GetDecimal(2);
                        }
                    }

                    if (decision == "APPROVED")
                    {
                        var auth = CheckAuthority(conn, "UNDERWRITER", productId, estimatedPremium.GetValueOrDefault(0));
                        if (!auth.allowed)
                            return Content(System.Net.HttpStatusCode.BadRequest, new { error = auth.message, authority = auth });
                    }

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.UnderwritingReferrals
SET StatusCode=@status, ReferralNotes = CASE WHEN @notes IS NULL THEN ReferralNotes ELSE @notes END, ResolvedDate=SYSUTCDATETIME()
WHERE ReferralId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@status", decision);
                        cmd.Parameters.AddWithValue("@notes",
                            string.IsNullOrWhiteSpace(request.Notes) ? (object)DBNull.Value : request.Notes.Trim());
                        cmd.ExecuteNonQuery();
                    }

                    var subStatus = decision == "APPROVED" ? "APPROVED" : "DECLINED";
                    using (var upd = new SqlCommand(
                        "UPDATE dbo.Submissions SET StatusCode=@st WHERE SubmissionId=@sid;", conn))
                    {
                        upd.Parameters.AddWithValue("@st", subStatus);
                        upd.Parameters.AddWithValue("@sid", submissionId);
                        upd.ExecuteNonQuery();
                    }

                    return Ok(new { id, decision, submissionId, submissionStatus = subStatus });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("referrals/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetReferral(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT r.ReferralId, r.SubmissionId, r.ReferralReasonCode, r.PriorityCode, r.StatusCode,
       r.AssignedTo, ISNULL(r.ReferralNotes, N'') AS ReferralNotes, r.CreatedDate, r.ResolvedDate,
       s.SubmissionNumber
FROM dbo.UnderwritingReferrals r
INNER JOIN dbo.Submissions s ON s.SubmissionId = r.SubmissionId
WHERE r.ReferralId=@id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return NotFound();
                        return Ok(new
                        {
                            id = r.GetInt32(0),
                            submissionId = r.GetInt32(1),
                            referralReason = r.GetString(2),
                            priority = r.GetString(3),
                            status = r.GetString(4),
                            assignedTo = r.IsDBNull(5) ? (int?)null : r.GetInt32(5),
                            notes = r.GetString(6),
                            createdDate = r.GetDateTime(7),
                            resolvedDate = r.IsDBNull(8) ? (DateTime?)null : r.GetDateTime(8),
                            submissionNumber = r.GetString(9)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class RatingRequest
        {
            public decimal? BasePremium { get; set; }
            public decimal? ExposureFactor { get; set; }
            public decimal? HazardFactor { get; set; }
            public decimal? ExperienceFactor { get; set; }
            public string Notes { get; set; }

            /// <summary>When true, uses PricingEngine + dbo.PricingRateTables instead of manual base×factors.</summary>
            public bool? UsePricingEngine { get; set; }
            public decimal? ExposureAmount { get; set; }
            public string ClassCode { get; set; }
            public string TerritoryCode { get; set; }
            public decimal? ScheduleMod { get; set; }
            public decimal? IncreasedLimitsFactor { get; set; }
        }

        [HttpGet]
        [Route("pricing/rates")]
        [AllowAnonymous]
        public IHttpActionResult GetPricingRates([FromUri] int productId, [FromUri] string classCode = null, [FromUri] string territoryCode = null)
        {
            if (productId <= 0) return BadRequest("productId is required.");
            try
            {
                using (var conn = OpenConnection())
                {
                    EnsurePricingTables(conn);
                    var items = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT PricingRateTableId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode,
       RateBasisCode, BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad,
       EffectiveDate, ExpirationDate
FROM dbo.PricingRateTables
WHERE ProductId=@pid AND IsActive=1
  AND EffectiveDate <= CAST(SYSUTCDATETIME() AS DATE)
  AND (ExpirationDate IS NULL OR ExpirationDate >= CAST(SYSUTCDATETIME() AS DATE))
  AND (@class IS NULL OR ClassCode=@class)
  AND (@terr IS NULL OR TerritoryCode=@terr OR TerritoryCode=N'ALL')
ORDER BY ClassCode, CASE WHEN TerritoryCode=N'ALL' THEN 1 ELSE 0 END, TerritoryCode;", conn))
                    {
                        cmd.Parameters.AddWithValue("@pid", productId);
                        cmd.Parameters.AddWithValue("@class", string.IsNullOrWhiteSpace(classCode) ? (object)DBNull.Value : classCode.Trim());
                        cmd.Parameters.AddWithValue("@terr", string.IsNullOrWhiteSpace(territoryCode) ? (object)DBNull.Value : territoryCode.Trim());
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                items.Add(new
                                {
                                    id = r.GetInt32(0),
                                    manualCode = r.GetString(1),
                                    manualVersion = r.GetString(2),
                                    lineOfBusiness = r.GetString(3),
                                    classCode = r.GetString(4),
                                    territoryCode = r.GetString(5),
                                    rateBasis = r.GetString(6),
                                    baseRate = r.GetDecimal(7),
                                    minimumPremium = r.GetDecimal(8),
                                    maximumPremium = r.GetDecimal(9),
                                    expenseLoad = r.GetDecimal(10),
                                    taxLoad = r.GetDecimal(11),
                                    terrorismLoad = r.GetDecimal(12),
                                    effectiveDate = r.GetDateTime(13),
                                    expirationDate = r.IsDBNull(14) ? (DateTime?)null : r.GetDateTime(14)
                                });
                            }
                        }
                    }
                    return Ok(new
                    {
                        productId,
                        engineVersion = PricingEngine.EngineVersion,
                        items,
                        note = "Demo commercial pricing tables — not certified actuarial loss costs.",
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("submissions/{id:int}/rate")]
        [AllowAnonymous]
        public IHttpActionResult RateSubmission(int id, [FromBody] RatingRequest request)
        {
            request = request ?? new RatingRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!SubmissionExists(conn, id)) return NotFound();
                    int customerId, productId;
                    int? brokerId = null;
                    string productCode = null;
                    using (var lookup = new SqlCommand(@"
SELECT s.CustomerId, s.ProductId, s.BrokerId, p.ProductCode
FROM dbo.Submissions s
INNER JOIN dbo.Products p ON p.ProductId = s.ProductId
WHERE s.SubmissionId=@id;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", id);
                        using (var r = lookup.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            customerId = r.GetInt32(0);
                            productId = r.GetInt32(1);
                            brokerId = r.IsDBNull(2) ? (int?)null : r.GetInt32(2);
                            productCode = r.GetString(3);
                        }
                    }

                    decimal calculated;
                    object factorsPayload;
                    object enginePayload = null;
                    string changeDesc;
                    object productFactorItems = null;

                    if (request.UsePricingEngine.GetValueOrDefault(false))
                    {
                        EnsurePricingTables(conn);
                        var rateRow = LookupPricingRate(conn, productId, request.ClassCode, request.TerritoryCode);
                        if (rateRow == null)
                        {
                            return BadRequest("No active pricing rate row for product/class/territory. Seed 16_pricing_rate_tables.sql or pick another class.");
                        }

                        var exposureAmt = request.ExposureAmount.GetValueOrDefault(1000000m);
                        if (exposureAmt <= 0m) return BadRequest("ExposureAmount must be greater than zero for engine pricing.");

                        var engine = new PricingEngine();
                        var result = engine.Calculate(new PricingInput
                        {
                            ProductCode = productCode,
                            ExposureAmount = exposureAmt,
                            ExperienceMod = request.ExperienceFactor,
                            ScheduleMod = request.ScheduleMod,
                            HazardFactor = request.HazardFactor,
                            IncreasedLimitsFactor = request.IncreasedLimitsFactor
                        }, rateRow);

                        calculated = result.FinalPremium;
                        factorsPayload = new
                        {
                            mode = "engine",
                            exposure = exposureAmt,
                            experience = request.ExperienceFactor.GetValueOrDefault(1m),
                            schedule = request.ScheduleMod.GetValueOrDefault(1m),
                            hazard = request.HazardFactor.GetValueOrDefault(1m),
                            ilf = request.IncreasedLimitsFactor.GetValueOrDefault(1m),
                            classCode = rateRow.ClassCode,
                            territoryCode = rateRow.TerritoryCode,
                            baseRate = rateRow.BaseRate,
                            // keep worksheet shape for SPA that reads factors.basePrem
                            basePrem = result.FinalPremium,
                            exposureFactor = 1m
                        };
                        enginePayload = result;
                        changeDesc = "Pricing engine " + result.EngineVersion + " " + result.ManualCode + "/" + result.ManualVersion
                            + " class=" + result.ClassCode + " terr=" + result.TerritoryCode
                            + (string.IsNullOrWhiteSpace(request.Notes) ? "" : ("; " + request.Notes.Trim()));

                        InsertPricingWorksheet(conn, id, null, productId, result);
                    }
                    else
                    {
                        var productFactors = LoadRatingFactorDefaults(conn, productId);
                        productFactorItems = productFactors.items;
                        var basePrem = request.BasePremium ?? productFactors.basePremium;
                        var exposure = request.ExposureFactor ?? productFactors.exposure;
                        var hazard = request.HazardFactor ?? productFactors.hazard;
                        var experience = request.ExperienceFactor ?? productFactors.experience;
                        calculated = Math.Round(basePrem * exposure * hazard * experience, 2);
                        factorsPayload = new { mode = "manual", basePrem, exposure, hazard, experience };
                        changeDesc = "Manual rating worksheet: base=" + basePrem + " factors=" + exposure + "/" + hazard + "/" + experience
                            + (string.IsNullOrWhiteSpace(request.Notes) ? "" : ("; " + request.Notes.Trim()));
                    }

                    var auth = CheckAuthority(conn, "UNDERWRITER", productId, calculated);
                    var quoteNumber = "QTE-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
                    var effective = DateTime.UtcNow.Date.AddDays(30);
                    int quoteId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Quotes
(QuoteNumber, SubmissionId, CustomerId, BrokerId, ProductId, StatusCode, QuotedPremium,
 EffectiveDate, ExpirationDate, QuoteValidUntil, CreatedBy, CreatedDate)
VALUES
(@number, @sid, @cid, @bid, @pid, N'Quoted', @prem, @eff, DATEADD(YEAR,1,@eff), DATEADD(DAY,30,CAST(SYSUTCDATETIME() AS DATE)), 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", quoteNumber);
                        cmd.Parameters.AddWithValue("@sid", id);
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@bid", (object)brokerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@pid", productId);
                        cmd.Parameters.AddWithValue("@prem", calculated);
                        cmd.Parameters.AddWithValue("@eff", effective);
                        quoteId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    InsertQuoteVersion(conn, quoteId, calculated, "Quoted", changeDesc);

                    if (request.UsePricingEngine.GetValueOrDefault(false))
                    {
                        try
                        {
                            using (var updWs = new SqlCommand(
                                "UPDATE dbo.PricingWorksheets SET QuoteId=@qid WHERE SubmissionId=@sid AND QuoteId IS NULL AND PricingWorksheetId=(SELECT MAX(PricingWorksheetId) FROM dbo.PricingWorksheets WHERE SubmissionId=@sid);", conn))
                            {
                                updWs.Parameters.AddWithValue("@qid", quoteId);
                                updWs.Parameters.AddWithValue("@sid", id);
                                updWs.ExecuteNonQuery();
                            }
                        }
                        catch { /* ignore */ }
                    }

                    using (var upd = new SqlCommand(
                        "UPDATE dbo.Submissions SET StatusCode=N'Quoted' WHERE SubmissionId=@id AND StatusCode IN (N'Pending', N'InReview', N'Received');", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }

                    return Ok(new
                    {
                        submissionId = id,
                        quoteId,
                        quoteNumber,
                        quotedPremium = calculated,
                        productId,
                        productCode,
                        factors = factorsPayload,
                        productFactors = productFactorItems,
                        pricing = enginePayload,
                        authority = auth,
                        withinAuthority = auth.allowed,
                        engineVersion = request.UsePricingEngine.GetValueOrDefault(false) ? PricingEngine.EngineVersion : null
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("submissions/{id:int}/rating-factors")]
        [AllowAnonymous]
        public IHttpActionResult GetSubmissionRatingFactors(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!SubmissionExists(conn, id)) return NotFound();
                    int productId;
                    string productName = null;
                    string productCode = null;
                    using (var cmd = new SqlCommand(@"
SELECT s.ProductId, p.ProductName, p.ProductCode
FROM dbo.Submissions s
INNER JOIN dbo.Products p ON p.ProductId = s.ProductId
WHERE s.SubmissionId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            productId = r.GetInt32(0);
                            productName = r.GetString(1);
                            productCode = r.GetString(2);
                        }
                    }

                    var defaults = LoadRatingFactorDefaults(conn, productId);
                    return Ok(new
                    {
                        submissionId = id,
                        productId,
                        productName,
                        productCode,
                        basePremium = defaults.basePremium,
                        exposureFactor = defaults.exposure,
                        hazardFactor = defaults.hazard,
                        experienceFactor = defaults.experience,
                        items = defaults.items,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class BindQuoteRequest
        {
            public bool? ForceOutsideAuthority { get; set; }
            public string PolicyNumber { get; set; }
        }

        [HttpPost]
        [Route("quotes/{id:int}/bind")]
        [AllowAnonymous]
        public IHttpActionResult BindQuote(int id, [FromBody] BindQuoteRequest request)
        {
            request = request ?? new BindQuoteRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    int customerId, productId;
                    int? brokerId = null;
                    int? submissionId = null;
                    decimal premium;
                    DateTime effective, expiration;
                    string status;
                    string quoteNumber;

                    using (var cmd = new SqlCommand(@"
SELECT QuoteId, QuoteNumber, CustomerId, BrokerId, ProductId, SubmissionId,
       QuotedPremium, EffectiveDate, ExpirationDate, StatusCode
FROM dbo.Quotes WHERE QuoteId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            quoteNumber = r.GetString(1);
                            customerId = r.GetInt32(2);
                            brokerId = r.IsDBNull(3) ? (int?)null : r.GetInt32(3);
                            productId = r.GetInt32(4);
                            submissionId = r.IsDBNull(5) ? (int?)null : r.GetInt32(5);
                            premium = r.GetDecimal(6);
                            effective = r.GetDateTime(7);
                            expiration = r.GetDateTime(8);
                            status = r.GetString(9);
                        }
                    }

                    if (string.Equals(status, "Bound", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(status, "Issued", StringComparison.OrdinalIgnoreCase))
                    {
                        return BadRequest("Quote is already bound.");
                    }

                    if (string.Equals(status, "Declined", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(status, "Expired", StringComparison.OrdinalIgnoreCase))
                    {
                        return BadRequest("Cannot bind a " + status + " quote.");
                    }

                    var auth = CheckAuthority(conn, "UNDERWRITER", productId, premium);
                    if (!auth.allowed && !request.ForceOutsideAuthority.GetValueOrDefault(false))
                    {
                        return Content(System.Net.HttpStatusCode.BadRequest, new
                        {
                            error = auth.message,
                            authority = auth,
                            withinAuthority = false
                        });
                    }

                    // Already bound to a policy?
                    using (var existing = new SqlCommand(
                        "SELECT TOP 1 PolicyId, PolicyNumber FROM dbo.Policies WHERE QuoteId=@qid AND IsDeleted=0;", conn))
                    {
                        existing.Parameters.AddWithValue("@qid", id);
                        using (var r = existing.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                return Ok(new
                                {
                                    quoteId = id,
                                    quoteNumber,
                                    policyId = r.GetInt32(0),
                                    policyNumber = r.GetString(1),
                                    alreadyBound = true,
                                    authority = auth
                                });
                            }
                        }
                    }

                    var policyNumber = string.IsNullOrWhiteSpace(request.PolicyNumber)
                        ? "POL-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.PolicyNumber.Trim();

                    int policyId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Policies
(
    PolicyNumber, CustomerId, BrokerId, ProductId, QuoteId, StatusCode,
    EffectiveDate, ExpirationDate, WrittenPremium, AnnualPremium,
    CurrencyCode, BillingFrequencyCode, CreatedBy, CreatedDate
)
VALUES
(
    @number, @cid, @bid, @pid, @qid, N'Active',
    @eff, @exp, @prem, @prem,
    N'USD', N'Annual', 1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", policyNumber);
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@bid", (object)brokerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@pid", productId);
                        cmd.Parameters.AddWithValue("@qid", id);
                        cmd.Parameters.AddWithValue("@eff", effective.Date);
                        cmd.Parameters.AddWithValue("@exp", expiration.Date);
                        cmd.Parameters.AddWithValue("@prem", premium);
                        policyId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    try
                    {
                        using (var ver = new SqlCommand(@"
INSERT INTO dbo.PolicyVersions
(PolicyId, VersionNumber, VersionTypeCode, EffectiveDate, ExpirationDate, ChangeDescription, CreatedBy, CreatedDate)
VALUES
(@pid, 1, N'NewBusiness', @eff, @exp, @desc, 1, SYSUTCDATETIME());", conn))
                        {
                            ver.Parameters.AddWithValue("@pid", policyId);
                            ver.Parameters.AddWithValue("@eff", effective.Date);
                            ver.Parameters.AddWithValue("@exp", expiration.Date);
                            ver.Parameters.AddWithValue("@desc", "Bound from quote " + quoteNumber);
                            ver.ExecuteNonQuery();
                        }
                    }
                    catch
                    {
                        // PolicyVersions optional
                    }

                    using (var upd = new SqlCommand(@"
UPDATE dbo.Quotes
SET StatusCode=N'Bound', ModifiedDate=SYSUTCDATETIME()
WHERE QuoteId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }

                    InsertQuoteVersion(conn, id, premium, "Bound",
                        "Bound to policy " + policyNumber
                        + (request.ForceOutsideAuthority.GetValueOrDefault(false) && !auth.allowed
                            ? " (forced outside authority)"
                            : ""));

                    if (submissionId.HasValue)
                    {
                        using (var upd = new SqlCommand(
                            "UPDATE dbo.Submissions SET StatusCode=N'Bound' WHERE SubmissionId=@id;", conn))
                        {
                            upd.Parameters.AddWithValue("@id", submissionId.Value);
                            upd.ExecuteNonQuery();
                        }
                    }

                    // Prospect → Active on bind (Suspended stays Suspended)
                    using (var promote = new SqlCommand(@"
UPDATE dbo.Customers
SET StatusCode = N'Active',
    ModifiedDate = SYSUTCDATETIME()
WHERE CustomerId = @id
  AND IsDeleted = 0
  AND StatusCode IN (N'Prospect', N'PROSPECT');", conn))
                    {
                        promote.Parameters.AddWithValue("@id", customerId);
                        promote.ExecuteNonQuery();
                    }

                    // Create a Posted invoice for the bound premium (balance open for AR)
                    string invoiceNumber = null;
                    int? invoiceId = null;
                    try
                    {
                        invoiceNumber = "INV-" + policyNumber;
                        using (var inv = new SqlCommand(@"
INSERT INTO dbo.Invoices
(InvoiceNumber, CustomerId, PolicyId, InvoiceDate, DueDate, StatusCode,
 SubtotalAmount, TaxAmount, TotalAmount, AmountPaid, CurrencyCode, CreatedBy, CreatedDate)
VALUES
(@number, @cid, @pid, CAST(SYSUTCDATETIME() AS DATE), DATEADD(DAY,30,CAST(SYSUTCDATETIME() AS DATE)), N'Posted',
 @prem, 0, @prem, 0, N'USD', 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                        {
                            inv.Parameters.AddWithValue("@number", invoiceNumber);
                            inv.Parameters.AddWithValue("@cid", customerId);
                            inv.Parameters.AddWithValue("@pid", policyId);
                            inv.Parameters.AddWithValue("@prem", premium);
                            invoiceId = Convert.ToInt32(inv.ExecuteScalar());
                        }
                    }
                    catch
                    {
                        invoiceNumber = null;
                        invoiceId = null;
                    }

                    return Ok(new
                    {
                        quoteId = id,
                        quoteNumber,
                        policyId,
                        policyNumber,
                        writtenPremium = premium,
                        submissionId,
                        invoiceId,
                        invoiceNumber,
                        authority = auth,
                        withinAuthority = auth.allowed,
                        forced = request.ForceOutsideAuthority.GetValueOrDefault(false) && !auth.allowed
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("quotes/{id:int}/versions")]
        [AllowAnonymous]
        public IHttpActionResult GetQuoteVersions(int id)
        {
            var items = new List<object>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT QuoteVersionId, VersionNumber, QuotedPremium, StatusCode, ISNULL(ChangeDescription,N''), CreatedDate
FROM dbo.QuoteVersions WHERE QuoteId=@id ORDER BY VersionNumber DESC;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            items.Add(new
                            {
                                id = r.GetInt32(0),
                                versionNumber = r.GetInt32(1),
                                quotedPremium = r.GetDecimal(2),
                                status = r.GetString(3),
                                changeDescription = r.GetString(4),
                                createdDate = r.GetDateTime(5)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
            return Ok(new { items, generatedAtUtc = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("authority")]
        [AllowAnonymous]
        public IHttpActionResult GetAuthority([FromUri] string roleCode = "UNDERWRITER", [FromUri] int? productId = null, [FromUri] decimal premium = 0)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    var auth = CheckAuthority(conn, roleCode, productId, premium);
                    return Ok(auth);
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static List<object> LoadRisks(SqlConnection conn, int submissionId)
        {
            var items = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT RiskId, RiskDescription, RiskTypeCode, LocationAddress, StateCode, ExposureAmount, CreatedDate
FROM dbo.Risks WHERE SubmissionId=@id ORDER BY CreatedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", submissionId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(new
                        {
                            id = r.GetInt32(0),
                            description = r.GetString(1),
                            riskType = r.GetString(2),
                            location = r.IsDBNull(3) ? null : r.GetString(3),
                            stateCode = r.IsDBNull(4) ? null : r.GetString(4),
                            exposureAmount = r.IsDBNull(5) ? (decimal?)null : r.GetDecimal(5),
                            createdDate = r.GetDateTime(6)
                        });
                    }
                }
            }
            return items;
        }

        private static List<object> LoadAssessments(SqlConnection conn, int submissionId)
        {
            var items = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT a.AssessmentId, a.RiskId, a.AssessmentTypeCode, a.Score, a.RatingCode,
       ISNULL(a.AssessmentNotes, N''), a.AssessmentDate
FROM dbo.RiskAssessments a
INNER JOIN dbo.Risks r ON r.RiskId = a.RiskId
WHERE r.SubmissionId=@id
ORDER BY a.AssessmentDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", submissionId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(new
                        {
                            id = r.GetInt32(0),
                            riskId = r.GetInt32(1),
                            assessmentType = r.GetString(2),
                            score = r.IsDBNull(3) ? (decimal?)null : r.GetDecimal(3),
                            ratingCode = r.IsDBNull(4) ? null : r.GetString(4),
                            notes = r.GetString(5),
                            assessmentDate = r.GetDateTime(6)
                        });
                    }
                }
            }
            return items;
        }

        private static List<object> LoadReferrals(SqlConnection conn, int submissionId)
        {
            var items = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT ReferralId, ReferralReasonCode, PriorityCode, StatusCode, AssignedTo,
       ISNULL(ReferralNotes,N''), CreatedDate, ResolvedDate
FROM dbo.UnderwritingReferrals WHERE SubmissionId=@id ORDER BY CreatedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", submissionId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(new
                        {
                            id = r.GetInt32(0),
                            reason = r.GetString(1),
                            priority = r.GetString(2),
                            status = r.GetString(3),
                            assignedTo = r.IsDBNull(4) ? (int?)null : r.GetInt32(4),
                            notes = r.GetString(5),
                            createdDate = r.GetDateTime(6),
                            resolvedDate = r.IsDBNull(7) ? (DateTime?)null : r.GetDateTime(7)
                        });
                    }
                }
            }
            return items;
        }

        private static bool SubmissionExists(SqlConnection conn, int id)
        {
            using (var chk = new SqlCommand("SELECT COUNT(1) FROM dbo.Submissions WHERE SubmissionId=@id;", conn))
            {
                chk.Parameters.AddWithValue("@id", id);
                return Convert.ToInt32(chk.ExecuteScalar()) > 0;
            }
        }

        private static dynamic CheckAuthority(SqlConnection conn, string roleCode, int? productId, decimal premium)
        {
            decimal maxPremium = 50000m;
            try
            {
                using (var cmd = new SqlCommand(@"
SELECT TOP 1 MaxPremium FROM dbo.UwAuthorityLimits
WHERE IsActive=1 AND RoleCode=@role
  AND (ProductId IS NULL OR ProductId=@pid)
ORDER BY CASE WHEN ProductId IS NULL THEN 1 ELSE 0 END, MaxPremium DESC;", conn))
                {
                    cmd.Parameters.AddWithValue("@role", roleCode ?? "UNDERWRITER");
                    cmd.Parameters.AddWithValue("@pid", productId.HasValue ? (object)productId.Value : DBNull.Value);
                    var o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value) maxPremium = Convert.ToDecimal(o);
                }
            }
            catch
            {
                // table may not exist yet
            }

            var allowed = premium <= maxPremium;
            return new
            {
                allowed,
                roleCode = roleCode ?? "UNDERWRITER",
                premium,
                maxPremium,
                message = allowed
                    ? "Within underwriting authority."
                    : ("Premium " + premium.ToString("0.00") + " exceeds authority limit " + maxPremium.ToString("0.00") + ".")
            };
        }

        private static RatingFactorDefaults LoadRatingFactorDefaults(SqlConnection conn, int productId)
        {
            var items = new List<object>();
            decimal basePremium = 5000m;
            decimal exposure = 1m;
            decimal hazard = 1m;
            decimal experience = 1m;

            try
            {
                using (var cmd = new SqlCommand(@"
SELECT FactorCode, FactorName, FactorTypeCode, DefaultValue, MinValue, MaxValue
FROM dbo.RatingFactors
WHERE ProductId=@pid
ORDER BY RatingFactorId;", conn))
                {
                    cmd.Parameters.AddWithValue("@pid", productId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var code = r.GetString(0);
                            var name = r.GetString(1);
                            var type = r.GetString(2);
                            var def = r.IsDBNull(3) ? (decimal?)null : r.GetDecimal(3);
                            items.Add(new
                            {
                                factorCode = code,
                                factorName = name,
                                factorType = type,
                                defaultValue = def,
                                minValue = r.IsDBNull(4) ? (decimal?)null : r.GetDecimal(4),
                                maxValue = r.IsDBNull(5) ? (decimal?)null : r.GetDecimal(5)
                            });

                            if (def == null) continue;
                            if (code.IndexOf("BASE", StringComparison.OrdinalIgnoreCase) >= 0
                                || string.Equals(type, "Currency", StringComparison.OrdinalIgnoreCase))
                            {
                                if (code.IndexOf("BASE", StringComparison.OrdinalIgnoreCase) >= 0)
                                    basePremium = def.Value;
                            }
                            if (code.IndexOf("EXPOSURE", StringComparison.OrdinalIgnoreCase) >= 0)
                                exposure = def.Value;
                            if (code.IndexOf("HAZARD", StringComparison.OrdinalIgnoreCase) >= 0)
                                hazard = def.Value;
                            if (code.IndexOf("EXPERIENCE", StringComparison.OrdinalIgnoreCase) >= 0)
                                experience = def.Value;
                        }
                    }
                }
            }
            catch
            {
                // RatingFactors may be empty
            }

            return new RatingFactorDefaults
            {
                basePremium = basePremium,
                exposure = exposure,
                hazard = hazard,
                experience = experience,
                items = items
            };
        }

        private class RatingFactorDefaults
        {
            public decimal basePremium;
            public decimal exposure;
            public decimal hazard;
            public decimal experience;
            public List<object> items;
        }

        private static void EnsurePricingTables(SqlConnection conn)
        {
            using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.PricingRateTables', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PricingRateTables
    (
        PricingRateTableId  INT IDENTITY(1,1) NOT NULL,
        ProductId           INT             NOT NULL,
        ManualCode          NVARCHAR(40)    NOT NULL,
        ManualVersion       NVARCHAR(20)    NOT NULL,
        LineOfBusinessCode  NVARCHAR(20)    NOT NULL,
        ClassCode           NVARCHAR(20)    NOT NULL,
        TerritoryCode       NVARCHAR(10)    NOT NULL CONSTRAINT DF_PricingRateTables_Territory DEFAULT (N'ALL'),
        RateBasisCode       NVARCHAR(20)    NOT NULL CONSTRAINT DF_PricingRateTables_Basis DEFAULT (N'PerThousand'),
        BaseRate            DECIMAL(18,6)   NOT NULL,
        MinimumPremium      DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PricingRateTables_Min DEFAULT (500),
        MaximumPremium      DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PricingRateTables_Max DEFAULT (5000000),
        ExpenseLoad         DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Exp DEFAULT (0.15),
        TaxLoad             DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Tax DEFAULT (0.00),
        TerrorismLoad       DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Tria DEFAULT (0.02),
        EffectiveDate       DATE            NOT NULL,
        ExpirationDate      DATE            NULL,
        IsActive            BIT             NOT NULL CONSTRAINT DF_PricingRateTables_Active DEFAULT (1),
        CreatedDate         DATETIME2(0)    NOT NULL CONSTRAINT DF_PricingRateTables_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PricingRateTables PRIMARY KEY CLUSTERED (PricingRateTableId)
    );
END
IF OBJECT_ID(N'dbo.PricingWorksheets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PricingWorksheets
    (
        PricingWorksheetId  INT IDENTITY(1,1) NOT NULL,
        SubmissionId        INT             NULL,
        QuoteId             INT             NULL,
        ProductId           INT             NOT NULL,
        EngineVersion       NVARCHAR(40)    NOT NULL,
        ManualCode          NVARCHAR(40)    NULL,
        ManualVersion       NVARCHAR(20)    NULL,
        ClassCode           NVARCHAR(20)    NULL,
        TerritoryCode       NVARCHAR(10)    NULL,
        ExposureAmount      DECIMAL(18,2)   NOT NULL,
        FinalPremium        DECIMAL(18,2)   NOT NULL,
        StepsJson           NVARCHAR(MAX)   NULL,
        CreatedBy           INT             NULL,
        CreatedDate         DATETIME2(0)    NOT NULL CONSTRAINT DF_PricingWorksheets_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PricingWorksheets PRIMARY KEY CLUSTERED (PricingWorksheetId)
    );
END;", conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static PricingRateRow LookupPricingRate(SqlConnection conn, int productId, string classCode, string territoryCode)
        {
            var cls = string.IsNullOrWhiteSpace(classCode) ? null : classCode.Trim();
            var terr = string.IsNullOrWhiteSpace(territoryCode) ? "ALL" : territoryCode.Trim();

            using (var cmd = new SqlCommand(@"
SELECT TOP 1 ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
       BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad
FROM dbo.PricingRateTables
WHERE ProductId=@pid AND IsActive=1
  AND EffectiveDate <= CAST(SYSUTCDATETIME() AS DATE)
  AND (ExpirationDate IS NULL OR ExpirationDate >= CAST(SYSUTCDATETIME() AS DATE))
  AND (@class IS NULL OR ClassCode=@class)
  AND (TerritoryCode=@terr OR TerritoryCode=N'ALL')
ORDER BY
  CASE WHEN @class IS NOT NULL AND ClassCode=@class THEN 0 ELSE 1 END,
  CASE WHEN TerritoryCode=@terr THEN 0 ELSE 1 END,
  PricingRateTableId;", conn))
            {
                cmd.Parameters.AddWithValue("@pid", productId);
                cmd.Parameters.AddWithValue("@class", (object)cls ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@terr", terr);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return new PricingRateRow
                    {
                        ManualCode = r.GetString(0),
                        ManualVersion = r.GetString(1),
                        LineOfBusinessCode = r.GetString(2),
                        ClassCode = r.GetString(3),
                        TerritoryCode = r.GetString(4),
                        RateBasisCode = r.GetString(5),
                        BaseRate = r.GetDecimal(6),
                        MinimumPremium = r.GetDecimal(7),
                        MaximumPremium = r.GetDecimal(8),
                        ExpenseLoad = r.GetDecimal(9),
                        TaxLoad = r.GetDecimal(10),
                        TerrorismLoad = r.GetDecimal(11)
                    };
                }
            }
        }

        private static void InsertPricingWorksheet(SqlConnection conn, int submissionId, int? quoteId, int productId, PricingResult result)
        {
            try
            {
                var stepsJson = JsonConvert.SerializeObject(result.Steps);
                using (var cmd = new SqlCommand(@"
INSERT INTO dbo.PricingWorksheets
(SubmissionId, QuoteId, ProductId, EngineVersion, ManualCode, ManualVersion, ClassCode, TerritoryCode,
 ExposureAmount, FinalPremium, StepsJson, CreatedBy, CreatedDate)
VALUES
(@sid, @qid, @pid, @eng, @man, @ver, @cls, @terr, @exp, @prem, @steps, 1, SYSUTCDATETIME());", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", submissionId);
                    cmd.Parameters.AddWithValue("@qid", quoteId.HasValue ? (object)quoteId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@pid", productId);
                    cmd.Parameters.AddWithValue("@eng", result.EngineVersion ?? "");
                    cmd.Parameters.AddWithValue("@man", (object)result.ManualCode ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ver", (object)result.ManualVersion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@cls", (object)result.ClassCode ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@terr", (object)result.TerritoryCode ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@exp", result.ExposureAmount);
                    cmd.Parameters.AddWithValue("@prem", result.FinalPremium);
                    cmd.Parameters.AddWithValue("@steps", (object)stepsJson ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // worksheet audit is best-effort
            }
        }

        internal static void InsertQuoteVersion(SqlConnection conn, int quoteId, decimal premium, string status, string description)
        {
            try
            {
                int next = 1;
                using (var ver = new SqlCommand(
                    "SELECT ISNULL(MAX(VersionNumber),0)+1 FROM dbo.QuoteVersions WHERE QuoteId=@id;", conn))
                {
                    ver.Parameters.AddWithValue("@id", quoteId);
                    next = Convert.ToInt32(ver.ExecuteScalar());
                }
                using (var cmd = new SqlCommand(@"
INSERT INTO dbo.QuoteVersions (QuoteId, VersionNumber, QuotedPremium, StatusCode, ChangeDescription, CreatedBy, CreatedDate)
VALUES (@qid, @num, @prem, @status, @desc, 1, SYSUTCDATETIME());", conn))
                {
                    cmd.Parameters.AddWithValue("@qid", quoteId);
                    cmd.Parameters.AddWithValue("@num", next);
                    cmd.Parameters.AddWithValue("@prem", premium);
                    cmd.Parameters.AddWithValue("@status", status);
                    cmd.Parameters.AddWithValue("@desc", Truncate(description ?? "", 500));
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // QuoteVersions table may not exist until seed 07 is applied
            }
        }

        private static object NullIfEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max) return value;
            return value.Substring(0, max - 3) + "...";
        }

        private static SqlConnection OpenConnection()
        {
            var cs = ConfigurationManager.ConnectionStrings["ApexDb"];
            var connectionString = cs != null && !string.IsNullOrWhiteSpace(cs.ConnectionString)
                ? cs.ConnectionString
                : @"Server=(localdb)\MSSQLLocalDB;Database=ApexInsurance;Integrated Security=true;MultipleActiveResultSets=true;";
            var conn = new SqlConnection(connectionString);
            conn.Open();
            return conn;
        }
    }
}
