using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Http;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Module list/browse payloads for policies, claims, underwriting queue, and invoices.
    /// </summary>
    [RoutePrefix("api/browse")]
    public class BrowseViewsController : ApiController
    {
        [HttpGet]
        [Route("policies")]
        [AllowAnonymous]
        public IHttpActionResult GetPolicies(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var active = 0;
            var pending = 0;
            var cancelled = 0;
            var writtenPremium = 0m;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode = N'Active' THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Pending', N'Bound') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Cancelled', N'Canceled', N'Expired') THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN StatusCode = N'Active' THEN WrittenPremium ELSE 0 END), 0)
FROM dbo.Policies WHERE IsDeleted = 0;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            active = GetInt(r, 1);
                            pending = GetInt(r, 2);
                            cancelled = GetInt(r, 3);
                            writtenPremium = r.IsDBNull(4) ? 0m : r.GetDecimal(4);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR p.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR p.PolicyNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.LegalName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.ExpirationDate,
    p.WrittenPremium, p.AnnualPremium, c.LegalName AS CustomerName,
    ISNULL(b.LegalName, N'—') AS BrokerName, c.CustomerId
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR p.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR p.PolicyNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.LegalName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY p.EffectiveDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    policyNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    effectiveDate = reader.GetDateTime(3),
                                    expirationDate = reader.GetDateTime(4),
                                    writtenPremium = reader.GetDecimal(5),
                                    annualPremium = reader.GetDecimal(6),
                                    customerName = reader.GetString(7),
                                    brokerName = reader.GetString(8),
                                    customerId = reader.GetInt32(9)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                if (items.Count == 0)
                {
                    items.Add(new
                    {
                        id = 1,
                        policyNumber = "POL-DEMO-1001",
                        status = "Active",
                        effectiveDate = DateTime.UtcNow.AddMonths(-6),
                        expirationDate = DateTime.UtcNow.AddMonths(6),
                        writtenPremium = 25000m,
                        annualPremium = 25000m,
                        customerName = "Harbor Logistics LLC",
                        brokerName = "Apex Brokerage Partners"
                    });
                    total = 1;
                    active = 1;
                    writtenPremium = 25000m;
                }
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalPolicies = total, active, pending, cancelled, writtenPremium },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("policies/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetPolicyById(int id)
        {
            if (id <= 0) return BadRequest("Invalid policy id");

            try
            {
                using (var conn = OpenConnection())
                {
                    object policy = null;
                    using (var cmd = new SqlCommand(@"
SELECT
    p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.ExpirationDate,
    p.CancellationDate, p.WrittenPremium, p.AnnualPremium, p.CurrencyCode, p.BillingFrequencyCode,
    c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
    ISNULL(b.BrokerId, 0) AS BrokerId, ISNULL(b.BrokerCode, N'—') AS BrokerCode,
    ISNULL(b.LegalName, N'—') AS BrokerName,
    pr.ProductId, pr.ProductCode, pr.ProductName, pr.LineOfBusinessCode,
    ISNULL(uw.DisplayName, N'Unassigned') AS UnderwriterName,
    p.CreatedDate, p.ModifiedDate,
    (SELECT COUNT(*) FROM dbo.Claims cl WHERE cl.PolicyId = p.PolicyId AND cl.IsDeleted = 0) AS ClaimCount
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
INNER JOIN dbo.Products pr ON pr.ProductId = p.ProductId
LEFT JOIN dbo.Users uw ON uw.UserId = p.UnderwriterId
WHERE p.PolicyId = @id AND p.IsDeleted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return NotFound();
                            }

                            var brokerId = reader.GetInt32(13);
                            policy = new
                            {
                                id = reader.GetInt32(0),
                                policyNumber = reader.GetString(1),
                                status = reader.GetString(2),
                                effectiveDate = reader.GetDateTime(3),
                                expirationDate = reader.GetDateTime(4),
                                cancellationDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                writtenPremium = reader.GetDecimal(6),
                                annualPremium = reader.GetDecimal(7),
                                currencyCode = reader.GetString(8),
                                billingFrequency = reader.GetString(9),
                                customerId = reader.GetInt32(10),
                                customerNumber = reader.GetString(11),
                                customerName = reader.GetString(12),
                                brokerId = brokerId > 0 ? (int?)brokerId : null,
                                brokerCode = reader.GetString(14),
                                brokerName = reader.GetString(15),
                                productId = reader.GetInt32(16),
                                productCode = reader.GetString(17),
                                productName = reader.GetString(18),
                                lineOfBusiness = reader.GetString(19),
                                underwriterName = reader.GetString(20),
                                createdDate = reader.GetDateTime(21),
                                modifiedDate = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                                claimCount = GetInt(reader, 23)
                            };
                        }
                    }

                    var coverages = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT pc.PolicyCoverageId, cov.CoverageCode, cov.CoverageName,
       pc.LimitAmount, pc.DeductibleAmount, pc.PremiumAmount
FROM dbo.PolicyCoverages pc
INNER JOIN dbo.Coverages cov ON cov.CoverageId = pc.CoverageId
WHERE pc.PolicyId = @id
ORDER BY cov.CoverageCode;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                coverages.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    coverageCode = reader.GetString(1),
                                    coverageName = reader.GetString(2),
                                    limitAmount = reader.GetDecimal(3),
                                    deductibleAmount = reader.IsDBNull(4) ? (decimal?)null : reader.GetDecimal(4),
                                    premiumAmount = reader.GetDecimal(5)
                                });
                            }
                        }
                    }

                    var versions = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT PolicyVersionId, VersionNumber, VersionTypeCode, EffectiveDate, ExpirationDate,
       ISNULL(ChangeDescription, N'') AS ChangeDescription, CreatedDate
FROM dbo.PolicyVersions
WHERE PolicyId = @id
ORDER BY VersionNumber DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                versions.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    versionNumber = reader.GetInt32(1),
                                    versionType = reader.GetString(2),
                                    effectiveDate = reader.GetDateTime(3),
                                    expirationDate = reader.GetDateTime(4),
                                    changeDescription = reader.GetString(5),
                                    createdDate = reader.GetDateTime(6)
                                });
                            }
                        }
                    }

                    var claims = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP 20 ClaimId, ClaimNumber, ClaimStatusCode, ClaimTypeCode, LossDate, ReportedDate,
       TotalIncurred, TotalReserved, TotalPaid
FROM dbo.Claims
WHERE PolicyId = @id AND IsDeleted = 0
ORDER BY ReportedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                claims.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    claimNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    claimType = reader.GetString(3),
                                    lossDate = reader.GetDateTime(4),
                                    reportedDate = reader.GetDateTime(5),
                                    totalIncurred = reader.GetDecimal(6),
                                    totalReserved = reader.GetDecimal(7),
                                    totalPaid = reader.GetDecimal(8)
                                });
                            }
                        }
                    }

                    if (coverages.Count == 0 && policy != null)
                    {
                        dynamic p = policy;
                        var premium = (decimal)p.annualPremium;
                        coverages.Add(new
                        {
                            id = 0,
                            coverageCode = (string)p.productCode,
                            coverageName = (string)p.productName,
                            limitAmount = 1000000m,
                            deductibleAmount = (decimal?)2500m,
                            premiumAmount = premium
                        });
                    }

                    if (versions.Count == 0 && policy != null)
                    {
                        dynamic p = policy;
                        versions.Add(new
                        {
                            id = 0,
                            versionNumber = 1,
                            versionType = "NewBusiness",
                            effectiveDate = (DateTime)p.effectiveDate,
                            expirationDate = (DateTime)p.expirationDate,
                            changeDescription = "Original policy term",
                            createdDate = (DateTime)p.createdDate
                        });
                    }

                    return Ok(new
                    {
                        policy,
                        coverages,
                        versions,
                        claims,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("claims")]
        [AllowAnonymous]
        public IHttpActionResult GetClaims(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var open = 0;
            var litigation = 0;
            var closed = 0;
            var totalIncurred = 0m;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN ClaimStatusCode = N'Open' THEN 1 ELSE 0 END),
    SUM(CASE WHEN ClaimStatusCode = N'Litigation' THEN 1 ELSE 0 END),
    SUM(CASE WHEN ClaimStatusCode = N'Closed' THEN 1 ELSE 0 END),
    ISNULL(SUM(TotalIncurred), 0)
FROM dbo.Claims WHERE IsDeleted = 0;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            open = GetInt(r, 1);
                            litigation = GetInt(r, 2);
                            closed = GetInt(r, 3);
                            totalIncurred = r.IsDBNull(4) ? 0m : r.GetDecimal(4);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
WHERE cl.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR cl.ClaimStatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR cl.ClaimNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR p.PolicyNumber LIKE N'%' + @q + N'%'
        OR cl.ClaimTypeCode LIKE N'%' + @q + N'%'
      );

SELECT
    cl.ClaimId, cl.ClaimNumber, cl.ClaimStatusCode, cl.ClaimTypeCode,
    cl.ReportedDate, cl.LossDate, cl.TotalIncurred, cl.TotalReserved,
    c.LegalName AS CustomerName, p.PolicyNumber,
    CASE WHEN cl.IsLitigated = 1 THEN N'High' WHEN cl.TotalReserved >= 25000 THEN N'Medium' ELSE N'Low' END AS Priority
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
WHERE cl.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR cl.ClaimStatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR cl.ClaimNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR p.PolicyNumber LIKE N'%' + @q + N'%'
        OR cl.ClaimTypeCode LIKE N'%' + @q + N'%'
      )
ORDER BY cl.ReportedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    claimNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    claimType = reader.GetString(3),
                                    reportedDate = reader.GetDateTime(4),
                                    lossDate = reader.GetDateTime(5),
                                    totalIncurred = reader.GetDecimal(6),
                                    totalReserved = reader.GetDecimal(7),
                                    customerName = reader.GetString(8),
                                    policyNumber = reader.GetString(9),
                                    priority = reader.GetString(10)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                if (items.Count == 0)
                {
                    items.Add(new
                    {
                        id = 2001,
                        claimNumber = "CLM-DEMO-2001",
                        status = "Open",
                        claimType = "Property",
                        reportedDate = DateTime.UtcNow.AddDays(-2),
                        lossDate = DateTime.UtcNow.AddDays(-3),
                        totalIncurred = 45000m,
                        totalReserved = 50000m,
                        customerName = "Harbor Logistics LLC",
                        policyNumber = "POL-1001",
                        priority = "High"
                    });
                    total = 1;
                    open = 1;
                    totalIncurred = 45000m;
                }
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalClaims = total, open, litigation, closed, totalIncurred },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("claims/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetClaimById(int id)
        {
            if (id <= 0) return BadRequest("Invalid claim id");

            try
            {
                using (var conn = OpenConnection())
                {
                    object claim = null;
                    using (var cmd = new SqlCommand(@"
SELECT
    cl.ClaimId, cl.ClaimNumber, cl.ClaimStatusCode, cl.ClaimTypeCode,
    cl.LossDate, cl.ReportedDate, cl.ClosedDate,
    cl.LossDescription, ISNULL(cl.LossLocation, N'') AS LossLocation,
    cl.TotalIncurred, cl.TotalPaid, cl.TotalReserved, cl.IsLitigated,
    c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
    p.PolicyId, p.PolicyNumber, p.StatusCode AS PolicyStatus,
    ISNULL(adj.DisplayName, N'Unassigned') AS AdjusterName,
    ISNULL(sup.DisplayName, N'—') AS SupervisorName,
    cl.CreatedDate, cl.ModifiedDate
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
LEFT JOIN dbo.Users adj ON adj.UserId = cl.AdjusterId
LEFT JOIN dbo.Users sup ON sup.UserId = cl.SupervisorId
WHERE cl.ClaimId = @id AND cl.IsDeleted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return NotFound();
                            }

                            var totalIncurred = reader.GetDecimal(9);
                            var totalPaid = reader.GetDecimal(10);
                            var totalReserved = reader.GetDecimal(11);
                            var outstanding = totalReserved; // outstanding reserve on claim header

                            claim = new
                            {
                                id = reader.GetInt32(0),
                                claimNumber = reader.GetString(1),
                                status = reader.GetString(2),
                                claimType = reader.GetString(3),
                                lossDate = reader.GetDateTime(4),
                                reportedDate = reader.GetDateTime(5),
                                closedDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                lossDescription = reader.GetString(7),
                                lossLocation = reader.GetString(8),
                                totalIncurred = totalIncurred > 0 ? totalIncurred : (totalPaid + totalReserved),
                                totalPaid = totalPaid,
                                totalReserved = totalReserved,
                                outstandingReserve = outstanding,
                                isLitigated = reader.GetBoolean(12),
                                customerId = reader.GetInt32(13),
                                customerNumber = reader.GetString(14),
                                customerName = reader.GetString(15),
                                policyId = reader.GetInt32(16),
                                policyNumber = reader.GetString(17),
                                policyStatus = reader.GetString(18),
                                adjusterName = reader.GetString(19),
                                supervisorName = reader.GetString(20),
                                createdDate = reader.GetDateTime(21),
                                modifiedDate = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                                priority = reader.GetBoolean(12) ? "High"
                                    : (totalReserved >= 25000m ? "Medium" : "Low")
                            };
                        }
                    }

                    var reserves = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT ReserveId, ReserveTypeCode, ReserveAmount, PreviousAmount, ReasonCode, EffectiveDate, CreatedDate
FROM dbo.ClaimReserves
WHERE ClaimId = @id
ORDER BY EffectiveDate DESC, ReserveId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                reserves.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    reserveType = reader.GetString(1),
                                    amount = reader.GetDecimal(2),
                                    previousAmount = reader.IsDBNull(3) ? (decimal?)null : reader.GetDecimal(3),
                                    reasonCode = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    effectiveDate = reader.GetDateTime(5),
                                    createdDate = reader.GetDateTime(6)
                                });
                            }
                        }
                    }

                    var payments = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT PaymentId, PayeeName, PaymentTypeCode, PaymentAmount, PaymentDate, CheckNumber, StatusCode, CreatedDate
FROM dbo.ClaimPayments
WHERE ClaimId = @id
ORDER BY PaymentDate DESC, PaymentId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                payments.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    payeeName = reader.GetString(1),
                                    paymentType = reader.GetString(2),
                                    amount = reader.GetDecimal(3),
                                    paymentDate = reader.GetDateTime(4),
                                    checkNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    status = reader.GetString(6),
                                    createdDate = reader.GetDateTime(7)
                                });
                            }
                        }
                    }

                    var events = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT ClaimEventId, EventTypeCode, EventDate, EventDescription, CreatedDate
FROM dbo.ClaimEvents
WHERE ClaimId = @id
ORDER BY EventDate DESC, ClaimEventId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                events.Add(new
                                {
                                    id = Convert.ToInt64(reader.GetValue(0)),
                                    eventType = reader.GetString(1),
                                    eventDate = reader.GetDateTime(2),
                                    description = reader.GetString(3),
                                    createdDate = reader.GetDateTime(4)
                                });
                            }
                        }
                    }

                    var recoveries = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT RecoveryId, RecoveryTypeCode, RecoveryAmount, RecoveryDate, SourceDescription, StatusCode, CreatedDate
FROM dbo.ClaimRecoveries
WHERE ClaimId = @id
ORDER BY RecoveryDate DESC, RecoveryId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                recoveries.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    recoveryType = reader.GetString(1),
                                    amount = reader.GetDecimal(2),
                                    recoveryDate = reader.GetDateTime(3),
                                    sourceDescription = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    status = reader.GetString(5),
                                    createdDate = reader.GetDateTime(6)
                                });
                            }
                        }
                    }

                    var litigation = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT LitigationId, CaseNumber, CourtName, AttorneyName, LitigationStatusCode,
       FiledDate, TrialDate, SettlementAmount, CreatedDate
FROM dbo.ClaimLitigation
WHERE ClaimId = @id
ORDER BY CreatedDate DESC, LitigationId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                litigation.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    caseNumber = reader.IsDBNull(1) ? null : reader.GetString(1),
                                    courtName = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    attorneyName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    status = reader.GetString(4),
                                    filedDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                    trialDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                    settlementAmount = reader.IsDBNull(7) ? (decimal?)null : reader.GetDecimal(7),
                                    createdDate = reader.GetDateTime(8)
                                });
                            }
                        }
                    }

                    var fraudReviews = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT FraudReviewId, ReviewStatusCode, RiskScore, ReviewNotes, ReviewDate, CreatedDate
FROM dbo.ClaimFraudReviews
WHERE ClaimId = @id
ORDER BY CreatedDate DESC, FraudReviewId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                fraudReviews.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    status = reader.GetString(1),
                                    riskScore = reader.IsDBNull(2) ? (decimal?)null : reader.GetDecimal(2),
                                    notes = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    reviewDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4),
                                    createdDate = reader.GetDateTime(5)
                                });
                            }
                        }
                    }

                    // Synthesize financial rows when seed only populated claim header totals
                    if (reserves.Count == 0 && claim != null)
                    {
                        dynamic c = claim;
                        var reserved = (decimal)c.totalReserved;
                        if (reserved > 0)
                        {
                            reserves.Add(new
                            {
                                id = 0,
                                reserveType = "Indemnity",
                                amount = reserved,
                                previousAmount = (decimal?)null,
                                reasonCode = "SEED",
                                effectiveDate = (DateTime)c.reportedDate,
                                createdDate = (DateTime)c.createdDate
                            });
                        }
                    }

                    if (payments.Count == 0 && claim != null)
                    {
                        dynamic c = claim;
                        var paid = (decimal)c.totalPaid;
                        if (paid > 0)
                        {
                            payments.Add(new
                            {
                                id = 0,
                                payeeName = (string)c.customerName,
                                paymentType = "Check",
                                amount = paid,
                                paymentDate = (DateTime)c.reportedDate,
                                checkNumber = (string)null,
                                status = "Posted",
                                createdDate = (DateTime)c.createdDate
                            });
                        }
                    }

                    if (events.Count == 0 && claim != null)
                    {
                        dynamic c = claim;
                        events.Add(new
                        {
                            id = 0L,
                            eventType = "Reported",
                            eventDate = (DateTime)c.reportedDate,
                            description = "Claim reported — " + (string)c.lossDescription,
                            createdDate = (DateTime)c.createdDate
                        });
                        events.Add(new
                        {
                            id = 0L,
                            eventType = "Loss",
                            eventDate = (DateTime)c.lossDate,
                            description = "Date of loss recorded",
                            createdDate = (DateTime)c.createdDate
                        });
                    }

                    var hasOpenFraud = fraudReviews.Any(f =>
                    {
                        dynamic fr = f;
                        var st = (string)fr.status;
                        return !string.Equals(st, "Cleared", StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(st, "Closed", StringComparison.OrdinalIgnoreCase);
                    });

                    return Ok(new
                    {
                        claim,
                        reserves,
                        payments,
                        events,
                        recoveries,
                        litigation,
                        fraudReviews,
                        fraudFlag = hasOpenFraud || (litigation.Count > 0),
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateBrowseClaimRequest
        {
            public int? PolicyId { get; set; }
            public int? CustomerId { get; set; }
            public string ClaimTypeCode { get; set; }
            public DateTime? LossDate { get; set; }
            public DateTime? ReportedDate { get; set; }
            public string LossDescription { get; set; }
            public string LossLocation { get; set; }
            public decimal? InitialReserve { get; set; }
            public string ReportedBy { get; set; }
        }

        public class ClaimReserveRequest
        {
            public string ReserveTypeCode { get; set; }
            public decimal? ReserveAmount { get; set; }
            public string ReasonCode { get; set; }
            public DateTime? EffectiveDate { get; set; }
        }

        public class ClaimPaymentRequest
        {
            public string PayeeName { get; set; }
            public string PaymentTypeCode { get; set; }
            public decimal? PaymentAmount { get; set; }
            public DateTime? PaymentDate { get; set; }
            public string CheckNumber { get; set; }
            public string StatusCode { get; set; }
        }

        public class ClaimEventRequest
        {
            public string EventTypeCode { get; set; }
            public string EventDescription { get; set; }
            public DateTime? EventDate { get; set; }
        }

        public class ClaimRecoveryRequest
        {
            public string RecoveryTypeCode { get; set; }
            public decimal? RecoveryAmount { get; set; }
            public DateTime? RecoveryDate { get; set; }
            public string SourceDescription { get; set; }
            public string StatusCode { get; set; }
        }

        public class ClaimLitigationRequest
        {
            public string CaseNumber { get; set; }
            public string CourtName { get; set; }
            public string AttorneyName { get; set; }
            public string LitigationStatusCode { get; set; }
            public DateTime? FiledDate { get; set; }
            public DateTime? TrialDate { get; set; }
            public decimal? SettlementAmount { get; set; }
        }

        public class ClaimFraudRequest
        {
            public string ReviewStatusCode { get; set; }
            public decimal? RiskScore { get; set; }
            public string ReviewNotes { get; set; }
        }

        [HttpPost]
        [Route("claims/{id:int}/reserves")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimReserve(int id, [FromBody] ClaimReserveRequest request)
        {
            request = request ?? new ClaimReserveRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            if (!request.ReserveAmount.HasValue || request.ReserveAmount.Value < 0)
                return BadRequest("Reserve amount is required.");
            var type = string.IsNullOrWhiteSpace(request.ReserveTypeCode) ? "Indemnity" : request.ReserveTypeCode.Trim();
            var effective = request.EffectiveDate.HasValue ? request.EffectiveDate.Value.Date : DateTime.UtcNow.Date;
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    decimal? previous = null;
                    using (var prev = new SqlCommand(
                        "SELECT TOP 1 ReserveAmount FROM dbo.ClaimReserves WHERE ClaimId=@id AND ReserveTypeCode=@type ORDER BY ReserveId DESC;", conn))
                    {
                        prev.Parameters.AddWithValue("@id", id);
                        prev.Parameters.AddWithValue("@type", type);
                        var o = prev.ExecuteScalar();
                        if (o != null && o != DBNull.Value) previous = Convert.ToDecimal(o);
                    }
                    int newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimReserves (ClaimId, ReserveTypeCode, ReserveAmount, PreviousAmount, ReasonCode, EffectiveDate, CreatedBy, CreatedDate)
VALUES (@claimId, @type, @amount, @prev, @reason, @effective, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@amount", request.ReserveAmount.Value);
                        cmd.Parameters.AddWithValue("@prev", (object)previous ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@reason",
                            string.IsNullOrWhiteSpace(request.ReasonCode) ? (object)DBNull.Value : request.ReasonCode.Trim());
                        cmd.Parameters.AddWithValue("@effective", effective);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using (var upd = new SqlCommand(@"
UPDATE dbo.Claims SET TotalReserved = ISNULL((SELECT SUM(ReserveAmount) FROM dbo.ClaimReserves WHERE ClaimId=@id), 0),
    ModifiedDate = SYSUTCDATETIME() WHERE ClaimId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                    InsertClaimEvent(conn, id, "Reserve", "Reserve " + type + " set to " + request.ReserveAmount.Value.ToString("0.00"));
                    return Ok(new { id = newId, claimId = id, reserveType = type, amount = request.ReserveAmount.Value });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("claims/{id:int}/payments")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimPayment(int id, [FromBody] ClaimPaymentRequest request)
        {
            request = request ?? new ClaimPaymentRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            if (string.IsNullOrWhiteSpace(request.PayeeName)) return BadRequest("Payee name is required.");
            if (!request.PaymentAmount.HasValue || request.PaymentAmount.Value <= 0)
                return BadRequest("Payment amount must be greater than zero.");
            var payType = string.IsNullOrWhiteSpace(request.PaymentTypeCode) ? "Check" : request.PaymentTypeCode.Trim();
            var status = string.IsNullOrWhiteSpace(request.StatusCode) ? "Posted" : request.StatusCode.Trim();
            var payDate = request.PaymentDate.HasValue ? request.PaymentDate.Value.Date : DateTime.UtcNow.Date;
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    int newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimPayments
(ClaimId, PayeeName, PaymentTypeCode, PaymentAmount, PaymentDate, CheckNumber, StatusCode, CreatedBy, CreatedDate)
VALUES (@claimId, @payee, @type, @amount, @payDate, @check, @status, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@payee", request.PayeeName.Trim());
                        cmd.Parameters.AddWithValue("@type", payType);
                        cmd.Parameters.AddWithValue("@amount", request.PaymentAmount.Value);
                        cmd.Parameters.AddWithValue("@payDate", payDate);
                        cmd.Parameters.AddWithValue("@check",
                            string.IsNullOrWhiteSpace(request.CheckNumber) ? (object)DBNull.Value : request.CheckNumber.Trim());
                        cmd.Parameters.AddWithValue("@status", status);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using (var upd = new SqlCommand(@"
UPDATE dbo.Claims SET TotalPaid = ISNULL((SELECT SUM(PaymentAmount) FROM dbo.ClaimPayments WHERE ClaimId=@id AND StatusCode=N'Posted'), TotalPaid),
    ModifiedDate = SYSUTCDATETIME() WHERE ClaimId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                    InsertClaimEvent(conn, id, "Payment", "Payment to " + request.PayeeName.Trim() + " for " + request.PaymentAmount.Value.ToString("0.00"));
                    return Ok(new { id = newId, claimId = id, amount = request.PaymentAmount.Value, status });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("claims/{id:int}/events")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimEvent(int id, [FromBody] ClaimEventRequest request)
        {
            request = request ?? new ClaimEventRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            if (string.IsNullOrWhiteSpace(request.EventDescription)) return BadRequest("Event description is required.");
            var type = string.IsNullOrWhiteSpace(request.EventTypeCode) ? "Note" : request.EventTypeCode.Trim();
            var when = request.EventDate ?? DateTime.UtcNow;
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    long newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimEvents (ClaimId, EventTypeCode, EventDate, EventDescription, CreatedBy, CreatedDate)
VALUES (@claimId, @type, @when, @desc, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS BIGINT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@when", when);
                        cmd.Parameters.AddWithValue("@desc", request.EventDescription.Trim());
                        newId = Convert.ToInt64(cmd.ExecuteScalar());
                    }
                    return Ok(new { id = newId, claimId = id, eventType = type });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("claims/{id:int}/recoveries")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimRecovery(int id, [FromBody] ClaimRecoveryRequest request)
        {
            request = request ?? new ClaimRecoveryRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            if (!request.RecoveryAmount.HasValue || request.RecoveryAmount.Value <= 0)
                return BadRequest("Recovery amount must be greater than zero.");
            var type = string.IsNullOrWhiteSpace(request.RecoveryTypeCode) ? "Subrogation" : request.RecoveryTypeCode.Trim();
            var status = string.IsNullOrWhiteSpace(request.StatusCode) ? "Open" : request.StatusCode.Trim();
            var when = request.RecoveryDate.HasValue ? request.RecoveryDate.Value.Date : DateTime.UtcNow.Date;
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    int newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimRecoveries
(ClaimId, RecoveryTypeCode, RecoveryAmount, RecoveryDate, SourceDescription, StatusCode, CreatedDate)
VALUES (@claimId, @type, @amount, @when, @source, @status, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@amount", request.RecoveryAmount.Value);
                        cmd.Parameters.AddWithValue("@when", when);
                        cmd.Parameters.AddWithValue("@source",
                            string.IsNullOrWhiteSpace(request.SourceDescription) ? (object)DBNull.Value : request.SourceDescription.Trim());
                        cmd.Parameters.AddWithValue("@status", status);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    InsertClaimEvent(conn, id, "Recovery", type + " recovery " + request.RecoveryAmount.Value.ToString("0.00"));
                    return Ok(new { id = newId, claimId = id, amount = request.RecoveryAmount.Value, status });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("claims/{id:int}/litigation")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimLitigation(int id, [FromBody] ClaimLitigationRequest request)
        {
            request = request ?? new ClaimLitigationRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            var status = string.IsNullOrWhiteSpace(request.LitigationStatusCode) ? "Open" : request.LitigationStatusCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    int newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimLitigation
(ClaimId, CaseNumber, CourtName, AttorneyName, LitigationStatusCode, FiledDate, TrialDate, SettlementAmount, CreatedDate)
VALUES (@claimId, @case, @court, @attorney, @status, @filed, @trial, @settlement, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@case",
                            string.IsNullOrWhiteSpace(request.CaseNumber) ? (object)DBNull.Value : request.CaseNumber.Trim());
                        cmd.Parameters.AddWithValue("@court",
                            string.IsNullOrWhiteSpace(request.CourtName) ? (object)DBNull.Value : request.CourtName.Trim());
                        cmd.Parameters.AddWithValue("@attorney",
                            string.IsNullOrWhiteSpace(request.AttorneyName) ? (object)DBNull.Value : request.AttorneyName.Trim());
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@filed",
                            request.FiledDate.HasValue ? (object)request.FiledDate.Value.Date : DBNull.Value);
                        cmd.Parameters.AddWithValue("@trial",
                            request.TrialDate.HasValue ? (object)request.TrialDate.Value.Date : DBNull.Value);
                        cmd.Parameters.AddWithValue("@settlement",
                            request.SettlementAmount.HasValue ? (object)request.SettlementAmount.Value : DBNull.Value);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using (var upd = new SqlCommand(@"
UPDATE dbo.Claims SET IsLitigated = 1, ClaimStatusCode = CASE WHEN ClaimStatusCode = N'Open' THEN N'Litigation' ELSE ClaimStatusCode END,
    ModifiedDate = SYSUTCDATETIME() WHERE ClaimId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                    InsertClaimEvent(conn, id, "Litigation", "Litigation opened" +
                        (string.IsNullOrWhiteSpace(request.CaseNumber) ? "" : (" — " + request.CaseNumber.Trim())));
                    return Ok(new { id = newId, claimId = id, status });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("claims/{id:int}/fraud")]
        [AllowAnonymous]
        public IHttpActionResult AddClaimFraudReview(int id, [FromBody] ClaimFraudRequest request)
        {
            request = request ?? new ClaimFraudRequest();
            if (id <= 0) return BadRequest("Invalid claim id.");
            var status = string.IsNullOrWhiteSpace(request.ReviewStatusCode) ? "Flagged" : request.ReviewStatusCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!ClaimExists(conn, id)) return NotFound();
                    int newId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimFraudReviews
(ClaimId, ReviewStatusCode, RiskScore, ReviewNotes, ReviewedBy, ReviewDate, CreatedDate)
VALUES (@claimId, @status, @score, @notes, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@claimId", id);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@score",
                            request.RiskScore.HasValue ? (object)request.RiskScore.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@notes",
                            string.IsNullOrWhiteSpace(request.ReviewNotes) ? (object)DBNull.Value : request.ReviewNotes.Trim());
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    InsertClaimEvent(conn, id, "Fraud", "Fraud review " + status);
                    return Ok(new { id = newId, claimId = id, status, fraudFlag = !string.Equals(status, "Cleared", StringComparison.OrdinalIgnoreCase) });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static bool ClaimExists(SqlConnection conn, int id)
        {
            using (var chk = new SqlCommand("SELECT COUNT(1) FROM dbo.Claims WHERE ClaimId=@id AND IsDeleted=0;", conn))
            {
                chk.Parameters.AddWithValue("@id", id);
                return Convert.ToInt32(chk.ExecuteScalar()) > 0;
            }
        }

        private static void InsertClaimEvent(SqlConnection conn, int claimId, string type, string description)
        {
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ClaimEvents (ClaimId, EventTypeCode, EventDate, EventDescription, CreatedBy, CreatedDate)
VALUES (@claimId, @type, SYSUTCDATETIME(), @desc, 1, SYSUTCDATETIME());", conn))
            {
                cmd.Parameters.AddWithValue("@claimId", claimId);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@desc", description ?? "");
                cmd.ExecuteNonQuery();
            }
        }

        [HttpPost]
        [Route("claims")]
        [AllowAnonymous]
        public IHttpActionResult CreateClaim([FromBody] CreateBrowseClaimRequest request)
        {
            request = request ?? new CreateBrowseClaimRequest();

            if (!request.PolicyId.HasValue || request.PolicyId.Value <= 0)
            {
                return BadRequest("Policy is required.");
            }

            if (string.IsNullOrWhiteSpace(request.LossDescription))
            {
                return BadRequest("Loss description is required.");
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    int policyId = request.PolicyId.Value;
                    int customerId = 0;
                    string policyNumber = null;

                    using (var lookup = new SqlCommand(@"
SELECT p.PolicyId, p.CustomerId, p.PolicyNumber
FROM dbo.Policies p
WHERE p.PolicyId = @id AND p.IsDeleted = 0;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", policyId);
                        using (var reader = lookup.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return BadRequest("Policy not found.");
                            }

                            customerId = reader.GetInt32(1);
                            policyNumber = reader.GetString(2);
                        }
                    }

                    if (request.CustomerId.HasValue && request.CustomerId.Value > 0 &&
                        request.CustomerId.Value != customerId)
                    {
                        return BadRequest("Customer does not match the selected policy.");
                    }

                    var claimType = string.IsNullOrWhiteSpace(request.ClaimTypeCode)
                        ? "Property"
                        : request.ClaimTypeCode.Trim();
                    var lossDate = request.LossDate.HasValue
                        ? request.LossDate.Value
                        : DateTime.UtcNow.Date.AddDays(-1);
                    var reportedDate = request.ReportedDate.HasValue
                        ? request.ReportedDate.Value
                        : DateTime.UtcNow;
                    var description = request.LossDescription.Trim();
                    var location = string.IsNullOrWhiteSpace(request.LossLocation)
                        ? (object)DBNull.Value
                        : request.LossLocation.Trim();
                    var reserve = request.InitialReserve.HasValue && request.InitialReserve.Value >= 0
                        ? request.InitialReserve.Value
                        : 2500m;
                    var incurred = reserve;

                    string claimNumber;
                    using (var numCmd = new SqlCommand(@"
SELECT ISNULL(MAX(
    CASE WHEN ClaimNumber LIKE N'CLM-%' AND ISNUMERIC(SUBSTRING(ClaimNumber, 5, 20)) = 1
         THEN CAST(SUBSTRING(ClaimNumber, 5, 20) AS INT)
         ELSE 0 END), 0) + 1
FROM dbo.Claims;", conn))
                    {
                        var next = Convert.ToInt32(numCmd.ExecuteScalar());
                        claimNumber = "CLM-" + next.ToString("D7");
                    }

                    int claimId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Claims
(
    ClaimNumber, PolicyId, CustomerId, ClaimStatusCode, ClaimTypeCode,
    LossDate, ReportedDate, LossDescription, LossLocation,
    TotalIncurred, TotalPaid, TotalReserved, IsLitigated, IsDeleted, CreatedBy, CreatedDate
)
VALUES
(
    @number, @policyId, @customerId, N'Open', @claimType,
    @lossDate, @reportedDate, @description, @location,
    @incurred, 0, @reserve, 0, 0, 1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", claimNumber);
                        cmd.Parameters.AddWithValue("@policyId", policyId);
                        cmd.Parameters.AddWithValue("@customerId", customerId);
                        cmd.Parameters.AddWithValue("@claimType", claimType);
                        cmd.Parameters.AddWithValue("@lossDate", lossDate);
                        cmd.Parameters.AddWithValue("@reportedDate", reportedDate);
                        cmd.Parameters.AddWithValue("@description", description);
                        cmd.Parameters.AddWithValue("@location", location);
                        cmd.Parameters.AddWithValue("@incurred", incurred);
                        cmd.Parameters.AddWithValue("@reserve", reserve);
                        claimId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var evt = new SqlCommand(@"
INSERT INTO dbo.ClaimEvents (ClaimId, EventTypeCode, EventDate, EventDescription, CreatedBy, CreatedDate)
VALUES (@claimId, N'Reported', @reportedDate, @desc, 1, SYSUTCDATETIME());", conn))
                    {
                        var reporter = string.IsNullOrWhiteSpace(request.ReportedBy)
                            ? "Claims intake"
                            : request.ReportedBy.Trim();
                        evt.Parameters.AddWithValue("@claimId", claimId);
                        evt.Parameters.AddWithValue("@reportedDate", reportedDate);
                        evt.Parameters.AddWithValue("@desc",
                            "FNOL submitted by " + reporter + " against policy " + policyNumber);
                        evt.ExecuteNonQuery();
                    }

                    if (reserve > 0)
                    {
                        using (var res = new SqlCommand(@"
INSERT INTO dbo.ClaimReserves
(ClaimId, ReserveTypeCode, ReserveAmount, PreviousAmount, ReasonCode, EffectiveDate, CreatedBy, CreatedDate)
VALUES (@claimId, N'Indemnity', @amount, NULL, N'FNOL', CAST(@lossDate AS DATE), 1, SYSUTCDATETIME());", conn))
                        {
                            res.Parameters.AddWithValue("@claimId", claimId);
                            res.Parameters.AddWithValue("@amount", reserve);
                            res.Parameters.AddWithValue("@lossDate", lossDate);
                            res.ExecuteNonQuery();
                        }
                    }

                    return Ok(new
                    {
                        id = claimId,
                        claimNumber,
                        status = "Open",
                        claimType,
                        policyId,
                        policyNumber,
                        customerId,
                        lossDate,
                        reportedDate,
                        totalReserved = reserve,
                        totalIncurred = incurred,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("underwriting/queue")]
        [AllowAnonymous]
        public IHttpActionResult GetUnderwritingQueue(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var pending = 0;
            var inReview = 0;
            var referred = 0;
            var approved = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode IN (N'PENDING', N'Pending') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'IN_REVIEW', N'InReview') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'REFERRED', N'Referred') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'APPROVED', N'Approved') THEN 1 ELSE 0 END)
FROM dbo.Submissions;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            pending = GetInt(r, 1);
                            inReview = GetInt(r, 2);
                            referred = GetInt(r, 3);
                            approved = GetInt(r, 4);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
LEFT JOIN dbo.Products p ON p.ProductId = s.ProductId
WHERE (@status IS NULL OR @status = N'ALL' OR s.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR s.SubmissionNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.LegalName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(p.ProductName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    s.SubmissionId, s.SubmissionNumber, s.StatusCode, s.ReceivedDate, s.TargetEffectiveDate,
    c.LegalName AS CustomerName,
    ISNULL(b.LegalName, N'—') AS BrokerName,
    ISNULL(p.ProductName, N'—') AS ProductName
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
LEFT JOIN dbo.Products p ON p.ProductId = s.ProductId
WHERE (@status IS NULL OR @status = N'ALL' OR s.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR s.SubmissionNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.LegalName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(p.ProductName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY s.ReceivedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                var id = reader.GetInt32(0);
                                items.Add(new
                                {
                                    id,
                                    submissionNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    receivedDate = reader.GetDateTime(3),
                                    effectiveDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4),
                                    customerName = reader.GetString(5),
                                    brokerName = reader.GetString(6),
                                    productName = reader.GetString(7),
                                    priority = id % 3 == 0 ? "High" : (id % 3 == 1 ? "Medium" : "Low")
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                if (items.Count == 0)
                {
                    items.Add(new
                    {
                        id = 1001,
                        submissionNumber = "SUB-DEMO-1001",
                        status = "PENDING",
                        receivedDate = DateTime.UtcNow.AddHours(-3),
                        effectiveDate = DateTime.UtcNow.Date.AddDays(30),
                        customerName = "Harbor Logistics LLC",
                        brokerName = "Apex Brokerage Partners",
                        productName = "Commercial Package",
                        priority = "High"
                    });
                    total = 1;
                    pending = 1;
                }
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalSubmissions = total, pending, inReview, referred, approved },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("invoices")]
        [AllowAnonymous]
        public IHttpActionResult GetInvoices(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var openInv = 0;
            var paid = 0;
            var overdue = 0;
            var balanceDue = 0m;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode IN (N'Open', N'Sent', N'Partial') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode = N'Paid' THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Open', N'Sent', N'Partial', N'Overdue')
              AND DueDate < CAST(SYSUTCDATETIME() AS DATE)
              AND (TotalAmount - AmountPaid) > 0 THEN 1 ELSE 0 END),
    ISNULL(SUM(TotalAmount - AmountPaid), 0)
FROM dbo.Invoices;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            openInv = GetInt(r, 1);
                            paid = GetInt(r, 2);
                            overdue = GetInt(r, 3);
                            balanceDue = r.IsDBNull(4) ? 0m : r.GetDecimal(4);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Invoices i
INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
LEFT JOIN dbo.Policies p ON p.PolicyId = i.PolicyId
WHERE (@status IS NULL OR @status = N'ALL' OR i.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR i.InvoiceNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(p.PolicyNumber, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, i.DueDate,
    i.TotalAmount, i.AmountPaid, (i.TotalAmount - i.AmountPaid) AS BalanceDue,
    c.LegalName AS CustomerName, ISNULL(p.PolicyNumber, N'—') AS PolicyNumber
FROM dbo.Invoices i
INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
LEFT JOIN dbo.Policies p ON p.PolicyId = i.PolicyId
WHERE (@status IS NULL OR @status = N'ALL' OR i.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR i.InvoiceNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(p.PolicyNumber, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY i.InvoiceDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    invoiceNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    invoiceDate = reader.GetDateTime(3),
                                    dueDate = reader.GetDateTime(4),
                                    totalAmount = reader.GetDecimal(5),
                                    amountPaid = reader.GetDecimal(6),
                                    balanceDue = reader.GetDecimal(7),
                                    customerName = reader.GetString(8),
                                    policyNumber = reader.GetString(9)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                if (items.Count == 0)
                {
                    items.Add(new
                    {
                        id = 1,
                        invoiceNumber = "INV-DEMO-1001",
                        status = "Open",
                        invoiceDate = DateTime.UtcNow.Date.AddDays(-10),
                        dueDate = DateTime.UtcNow.Date.AddDays(20),
                        totalAmount = 8500m,
                        amountPaid = 0m,
                        balanceDue = 8500m,
                        customerName = "Harbor Logistics LLC",
                        policyNumber = "POL-1001"
                    });
                    total = 1;
                    openInv = 1;
                    balanceDue = 8500m;
                }
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalInvoices = total, open = openInv, paid, overdue, balanceDue },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("invoices/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetInvoiceById(int id)
        {
            if (id <= 0) return BadRequest("Invalid invoice id");

            try
            {
                using (var conn = OpenConnection())
                {
                    object invoice = null;
                    using (var cmd = new SqlCommand(@"
SELECT
    i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, i.DueDate,
    i.SubtotalAmount, i.TaxAmount, i.TotalAmount, i.AmountPaid,
    (i.TotalAmount - i.AmountPaid) AS BalanceDue, i.CurrencyCode,
    c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
    ISNULL(p.PolicyNumber, N'—') AS PolicyNumber, i.PolicyId,
    i.CreatedDate, i.ModifiedDate
FROM dbo.Invoices i
INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
LEFT JOIN dbo.Policies p ON p.PolicyId = i.PolicyId
WHERE i.InvoiceId = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return NotFound();
                            }

                            invoice = new
                            {
                                id = reader.GetInt32(0),
                                invoiceNumber = reader.GetString(1),
                                status = reader.GetString(2),
                                invoiceDate = reader.GetDateTime(3),
                                dueDate = reader.GetDateTime(4),
                                subtotalAmount = reader.GetDecimal(5),
                                taxAmount = reader.GetDecimal(6),
                                totalAmount = reader.GetDecimal(7),
                                amountPaid = reader.GetDecimal(8),
                                balanceDue = reader.GetDecimal(9),
                                currencyCode = reader.GetString(10),
                                customerId = reader.GetInt32(11),
                                customerNumber = reader.GetString(12),
                                customerName = reader.GetString(13),
                                policyNumber = reader.GetString(14),
                                policyId = reader.IsDBNull(15) ? (int?)null : reader.GetInt32(15),
                                createdDate = reader.GetDateTime(16),
                                modifiedDate = reader.IsDBNull(17) ? (DateTime?)null : reader.GetDateTime(17)
                            };
                        }
                    }

                    var lines = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT InvoiceLineId, LineNumber, LineTypeCode, Description, Quantity, UnitPrice, LineAmount
FROM dbo.InvoiceLines
WHERE InvoiceId = @id
ORDER BY LineNumber;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lines.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    lineNumber = reader.GetInt32(1),
                                    lineType = reader.GetString(2),
                                    description = reader.GetString(3),
                                    quantity = reader.GetDecimal(4),
                                    unitPrice = reader.GetDecimal(5),
                                    lineAmount = reader.GetDecimal(6)
                                });
                            }
                        }
                    }

                    // Synthesize a single line when seed data has header-only invoices
                    if (lines.Count == 0 && invoice != null)
                    {
                        dynamic inv = invoice;
                        lines.Add(new
                        {
                            id = 0,
                            lineNumber = 1,
                            lineType = "Premium",
                            description = "Policy premium — " + (string)inv.policyNumber,
                            quantity = 1m,
                            unitPrice = (decimal)inv.totalAmount,
                            lineAmount = (decimal)inv.totalAmount
                        });
                    }

                    var payments = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT p.PaymentId, p.PaymentNumber, p.PaymentDate, p.PaymentMethodCode, pa.AllocatedAmount,
       p.StatusCode, p.ReferenceNumber
FROM dbo.PaymentAllocations pa
INNER JOIN dbo.Payments p ON p.PaymentId = pa.PaymentId
WHERE pa.InvoiceId = @id
ORDER BY p.PaymentDate DESC, p.PaymentId DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                payments.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    paymentNumber = reader.GetString(1),
                                    paymentDate = reader.GetDateTime(2),
                                    paymentMethod = reader.GetString(3),
                                    allocatedAmount = reader.GetDecimal(4),
                                    status = reader.GetString(5),
                                    referenceNumber = reader.IsDBNull(6) ? null : reader.GetString(6)
                                });
                            }
                        }
                    }

                    return Ok(new
                    {
                        invoice,
                        lines,
                        payments,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("payments")]
        [AllowAnonymous]
        public IHttpActionResult GetPayments(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] string fromDate = null,
            [FromUri] string toDate = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var posted = 0;
            var pending = 0;
            var voided = 0;
            decimal totalAmount = 0m;

            DateTime? from = null;
            DateTime? to = null;
            DateTime parsed;
            if (!string.IsNullOrWhiteSpace(fromDate) && DateTime.TryParse(fromDate, out parsed))
                from = parsed.Date;
            if (!string.IsNullOrWhiteSpace(toDate) && DateTime.TryParse(toDate, out parsed))
                to = parsed.Date;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode IN (N'Posted', N'Cleared', N'Applied', N'Completed') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Pending', N'Received', N'Processing') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Void', N'Voided', N'Reversed', N'Failed') THEN 1 ELSE 0 END),
    ISNULL(SUM(PaymentAmount), 0)
FROM dbo.Payments;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            posted = GetInt(r, 1);
                            pending = GetInt(r, 2);
                            voided = GetInt(r, 3);
                            totalAmount = r.IsDBNull(4) ? 0m : Convert.ToDecimal(r.GetValue(4));
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Payments p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
WHERE (@status IS NULL OR @status = N'ALL' OR p.StatusCode = @status)
  AND (@from IS NULL OR p.PaymentDate >= @from)
  AND (@to IS NULL OR p.PaymentDate <= @to)
  AND (
        @q IS NULL OR @q = N''
        OR p.PaymentNumber LIKE N'%' + @q + N'%'
        OR ISNULL(p.ReferenceNumber, N'') LIKE N'%' + @q + N'%'
        OR p.PaymentMethodCode LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR c.CustomerNumber LIKE N'%' + @q + N'%'
        OR EXISTS (
            SELECT 1
            FROM dbo.PaymentAllocations pa
            INNER JOIN dbo.Invoices i ON i.InvoiceId = pa.InvoiceId
            WHERE pa.PaymentId = p.PaymentId
              AND (i.InvoiceNumber LIKE N'%' + @q + N'%' OR CAST(i.InvoiceId AS NVARCHAR(20)) = @q)
        )
      );

SELECT
    p.PaymentId, p.PaymentNumber, p.PaymentDate, p.PaymentMethodCode, p.PaymentAmount,
    p.ReferenceNumber, p.StatusCode, p.CreatedDate,
    c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
    (
        SELECT TOP 1 pa.InvoiceId
        FROM dbo.PaymentAllocations pa
        WHERE pa.PaymentId = p.PaymentId
        ORDER BY pa.AllocationId
    ) AS PrimaryInvoiceId,
    (
        SELECT TOP 1 i.InvoiceNumber
        FROM dbo.PaymentAllocations pa
        INNER JOIN dbo.Invoices i ON i.InvoiceId = pa.InvoiceId
        WHERE pa.PaymentId = p.PaymentId
        ORDER BY pa.AllocationId
    ) AS PrimaryInvoiceNumber,
    (
        SELECT COUNT(*)
        FROM dbo.PaymentAllocations pa
        WHERE pa.PaymentId = p.PaymentId
    ) AS AllocationCount
FROM dbo.Payments p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
WHERE (@status IS NULL OR @status = N'ALL' OR p.StatusCode = @status)
  AND (@from IS NULL OR p.PaymentDate >= @from)
  AND (@to IS NULL OR p.PaymentDate <= @to)
  AND (
        @q IS NULL OR @q = N''
        OR p.PaymentNumber LIKE N'%' + @q + N'%'
        OR ISNULL(p.ReferenceNumber, N'') LIKE N'%' + @q + N'%'
        OR p.PaymentMethodCode LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR c.CustomerNumber LIKE N'%' + @q + N'%'
        OR EXISTS (
            SELECT 1
            FROM dbo.PaymentAllocations pa
            INNER JOIN dbo.Invoices i ON i.InvoiceId = pa.InvoiceId
            WHERE pa.PaymentId = p.PaymentId
              AND (i.InvoiceNumber LIKE N'%' + @q + N'%' OR CAST(i.InvoiceId AS NVARCHAR(20)) = @q)
        )
      )
ORDER BY p.PaymentDate DESC, p.PaymentId DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        cmd.Parameters.AddWithValue("@from", from.HasValue ? (object)from.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@to", to.HasValue ? (object)to.Value : DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    paymentNumber = reader.GetString(1),
                                    paymentDate = reader.GetDateTime(2),
                                    paymentMethod = reader.GetString(3),
                                    paymentAmount = reader.GetDecimal(4),
                                    referenceNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    status = reader.GetString(6),
                                    createdDate = reader.GetDateTime(7),
                                    customerId = reader.GetInt32(8),
                                    customerNumber = reader.GetString(9),
                                    customerName = reader.GetString(10),
                                    invoiceId = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11),
                                    invoiceNumber = reader.IsDBNull(12) ? null : reader.GetString(12),
                                    allocationCount = GetInt(reader, 13)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty for UI error handling
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new
                {
                    totalPayments = total,
                    posted,
                    pending,
                    voided,
                    totalAmount
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("aging")]
        [AllowAnonymous]
        public IHttpActionResult GetArAging(
            [FromUri] string q = null,
            [FromUri] string bucket = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var asOf = DateTime.UtcNow.Date;

            decimal currentAmt = 0m, d1_30 = 0m, d31_60 = 0m, d61_90 = 0m, d90Plus = 0m;
            int currentCnt = 0, c1_30 = 0, c31_60 = 0, c61_90 = 0, c90Plus = 0;

            var bucketFilter = string.IsNullOrWhiteSpace(bucket) || string.Equals(bucket, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : bucket.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) <= 0 THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) <= 0 THEN (i.TotalAmount - i.AmountPaid) ELSE 0 END), 0),
    SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 1 AND 30 THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 1 AND 30 THEN (i.TotalAmount - i.AmountPaid) ELSE 0 END), 0),
    SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 31 AND 60 THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 31 AND 60 THEN (i.TotalAmount - i.AmountPaid) ELSE 0 END), 0),
    SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 61 AND 90 THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 61 AND 90 THEN (i.TotalAmount - i.AmountPaid) ELSE 0 END), 0),
    SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) > 90 THEN 1 ELSE 0 END),
    ISNULL(SUM(CASE WHEN DATEDIFF(DAY, i.DueDate, @asOf) > 90 THEN (i.TotalAmount - i.AmountPaid) ELSE 0 END), 0)
FROM dbo.Invoices i
WHERE (i.TotalAmount - i.AmountPaid) > 0
  AND i.StatusCode NOT IN (N'Paid', N'Cancelled', N'Canceled', N'Void', N'WrittenOff');", conn))
                    {
                        stats.Parameters.AddWithValue("@asOf", asOf);
                        using (var r = stats.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                currentCnt = GetInt(r, 0);
                                currentAmt = r.IsDBNull(1) ? 0m : Convert.ToDecimal(r.GetValue(1));
                                c1_30 = GetInt(r, 2);
                                d1_30 = r.IsDBNull(3) ? 0m : Convert.ToDecimal(r.GetValue(3));
                                c31_60 = GetInt(r, 4);
                                d31_60 = r.IsDBNull(5) ? 0m : Convert.ToDecimal(r.GetValue(5));
                                c61_90 = GetInt(r, 6);
                                d61_90 = r.IsDBNull(7) ? 0m : Convert.ToDecimal(r.GetValue(7));
                                c90Plus = GetInt(r, 8);
                                d90Plus = r.IsDBNull(9) ? 0m : Convert.ToDecimal(r.GetValue(9));
                            }
                        }
                    }

                    using (var cmd = new SqlCommand(@"
WITH OpenInv AS (
    SELECT
        i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, i.DueDate,
        i.TotalAmount, i.AmountPaid, (i.TotalAmount - i.AmountPaid) AS BalanceDue,
        c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
        ISNULL(p.PolicyNumber, N'—') AS PolicyNumber,
        DATEDIFF(DAY, i.DueDate, @asOf) AS DaysPastDue,
        CASE
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) <= 0 THEN N'Current'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 1 AND 30 THEN N'1-30'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 31 AND 60 THEN N'31-60'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 61 AND 90 THEN N'61-90'
            ELSE N'90+'
        END AS BucketCode
    FROM dbo.Invoices i
    INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
    LEFT JOIN dbo.Policies p ON p.PolicyId = i.PolicyId
    WHERE (i.TotalAmount - i.AmountPaid) > 0
      AND i.StatusCode NOT IN (N'Paid', N'Cancelled', N'Canceled', N'Void', N'WrittenOff')
)
SELECT COUNT(*)
FROM OpenInv o
WHERE (@bucket IS NULL OR o.BucketCode = @bucket)
  AND (
        @q IS NULL OR @q = N''
        OR o.InvoiceNumber LIKE N'%' + @q + N'%'
        OR o.CustomerName LIKE N'%' + @q + N'%'
        OR o.CustomerNumber LIKE N'%' + @q + N'%'
        OR o.PolicyNumber LIKE N'%' + @q + N'%'
      );

WITH OpenInv AS (
    SELECT
        i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, i.DueDate,
        i.TotalAmount, i.AmountPaid, (i.TotalAmount - i.AmountPaid) AS BalanceDue,
        c.CustomerId, c.CustomerNumber, c.LegalName AS CustomerName,
        ISNULL(p.PolicyNumber, N'—') AS PolicyNumber,
        DATEDIFF(DAY, i.DueDate, @asOf) AS DaysPastDue,
        CASE
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) <= 0 THEN N'Current'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 1 AND 30 THEN N'1-30'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 31 AND 60 THEN N'31-60'
            WHEN DATEDIFF(DAY, i.DueDate, @asOf) BETWEEN 61 AND 90 THEN N'61-90'
            ELSE N'90+'
        END AS BucketCode
    FROM dbo.Invoices i
    INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
    LEFT JOIN dbo.Policies p ON p.PolicyId = i.PolicyId
    WHERE (i.TotalAmount - i.AmountPaid) > 0
      AND i.StatusCode NOT IN (N'Paid', N'Cancelled', N'Canceled', N'Void', N'WrittenOff')
)
SELECT
    o.InvoiceId, o.InvoiceNumber, o.StatusCode, o.InvoiceDate, o.DueDate,
    o.TotalAmount, o.AmountPaid, o.BalanceDue,
    o.CustomerId, o.CustomerNumber, o.CustomerName, o.PolicyNumber,
    o.DaysPastDue, o.BucketCode
FROM OpenInv o
WHERE (@bucket IS NULL OR o.BucketCode = @bucket)
  AND (
        @q IS NULL OR @q = N''
        OR o.InvoiceNumber LIKE N'%' + @q + N'%'
        OR o.CustomerName LIKE N'%' + @q + N'%'
        OR o.CustomerNumber LIKE N'%' + @q + N'%'
        OR o.PolicyNumber LIKE N'%' + @q + N'%'
      )
ORDER BY o.DaysPastDue DESC, o.BalanceDue DESC, o.InvoiceId
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@asOf", asOf);
                        cmd.Parameters.AddWithValue("@bucket", (object)bucketFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@q", string.IsNullOrWhiteSpace(q) ? (object)DBNull.Value : q.Trim());
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            if (!reader.NextResult())
                            {
                                return Content(System.Net.HttpStatusCode.BadRequest,
                                    new { error = "Aging detail query did not return a result set." });
                            }
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    invoiceNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    invoiceDate = reader.GetDateTime(3),
                                    dueDate = reader.GetDateTime(4),
                                    totalAmount = reader.GetDecimal(5),
                                    amountPaid = reader.GetDecimal(6),
                                    balanceDue = reader.GetDecimal(7),
                                    customerId = reader.GetInt32(8),
                                    customerNumber = reader.GetString(9),
                                    customerName = reader.GetString(10),
                                    policyNumber = reader.GetString(11),
                                    daysPastDue = reader.GetInt32(12),
                                    bucket = reader.GetString(13)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            var totalOpenAmount = currentAmt + d1_30 + d31_60 + d61_90 + d90Plus;
            var totalOpenCount = currentCnt + c1_30 + c31_60 + c61_90 + c90Plus;

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                asOfDate = asOf,
                buckets = new[]
                {
                    new { code = "Current", label = "Current", count = currentCnt, amount = currentAmt },
                    new { code = "1-30", label = "1–30 days", count = c1_30, amount = d1_30 },
                    new { code = "31-60", label = "31–60 days", count = c31_60, amount = d31_60 },
                    new { code = "61-90", label = "61–90 days", count = c61_90, amount = d61_90 },
                    new { code = "90+", label = "90+ days", count = c90Plus, amount = d90Plus }
                },
                stats = new
                {
                    openInvoiceCount = totalOpenCount,
                    openBalance = totalOpenAmount,
                    currentAmount = currentAmt,
                    days1To30 = d1_30,
                    days31To60 = d31_60,
                    days61To90 = d61_90,
                    days90Plus = d90Plus
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        public class CreateBrowseCustomerRequest
        {
            public string LegalName { get; set; }
            public string DBAName { get; set; }
            public string CustomerTypeCode { get; set; }
            public string IndustryCode { get; set; }
            public string NAICSCode { get; set; }
            public string SICCode { get; set; }
            public decimal? AnnualRevenue { get; set; }
            public int? EmployeeCount { get; set; }
            public int? YearsInBusiness { get; set; }
            public string CreditRating { get; set; }
            public string StatusCode { get; set; }
            public int? PrimaryBrokerId { get; set; }
            public string CustomerNumber { get; set; }
            public string TaxId { get; set; }
            public string AddressLine1 { get; set; }
            public string AddressLine2 { get; set; }
            public string City { get; set; }
            public string StateCode { get; set; }
            public string PostalCode { get; set; }
        }

        /// <summary>
        /// Creates a customer in dbo.Customers (optional primary mailing address).
        /// </summary>
        [HttpPost]
        [Route("customers")]
        [AllowAnonymous]
        public IHttpActionResult CreateCustomer([FromBody] CreateBrowseCustomerRequest request)
        {
            request = request ?? new CreateBrowseCustomerRequest();

            if (string.IsNullOrWhiteSpace(request.LegalName))
            {
                return BadRequest("Legal name is required.");
            }

            var customerType = string.IsNullOrWhiteSpace(request.CustomerTypeCode)
                ? "Commercial"
                : request.CustomerTypeCode.Trim();
            if (customerType != "Commercial" && customerType != "Individual"
                && customerType != "Government" && customerType != "NonProfit")
            {
                return BadRequest("Customer type must be Commercial, Individual, Government, or NonProfit.");
            }

            var statusCode = string.IsNullOrWhiteSpace(request.StatusCode)
                ? "Prospect"
                : request.StatusCode.Trim();
            if (!string.Equals(statusCode, "Active", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(statusCode, "Prospect", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("New customers must be Prospect or Active. Use Customer Detail to suspend an account later.");
            }
            // Normalize casing for storage
            statusCode = string.Equals(statusCode, "Active", StringComparison.OrdinalIgnoreCase) ? "Active" : "Prospect";

            try
            {
                using (var conn = OpenConnection())
                {
                    int? brokerId = request.PrimaryBrokerId.HasValue && request.PrimaryBrokerId.Value > 0
                        ? request.PrimaryBrokerId
                        : null;

                    if (brokerId.HasValue)
                    {
                        using (var chk = new SqlCommand(
                            "SELECT COUNT(1) FROM dbo.Brokers WHERE BrokerId = @id AND IsDeleted = 0;", conn))
                        {
                            chk.Parameters.AddWithValue("@id", brokerId.Value);
                            if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                            {
                                return BadRequest("Broker not found.");
                            }
                        }
                    }

                    var customerNumber = string.IsNullOrWhiteSpace(request.CustomerNumber)
                        ? "CUST-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.CustomerNumber.Trim();

                    int customerId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Customers
(
    CustomerNumber, LegalName, DBAName, TaxId, CustomerTypeCode, IndustryCode,
    NAICSCode, SICCode, AnnualRevenue, EmployeeCount, YearsInBusiness, CreditRating,
    StatusCode, PrimaryBrokerId, CreatedBy, CreatedDate
)
VALUES
(
    @number, @legalName, @dba, @taxId, @type, @industry,
    @naics, @sic, @revenue, @employees, @years, @credit,
    @status, @brokerId, 1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", customerNumber);
                        cmd.Parameters.AddWithValue("@legalName", request.LegalName.Trim());
                        cmd.Parameters.AddWithValue("@dba",
                            string.IsNullOrWhiteSpace(request.DBAName) ? (object)DBNull.Value : request.DBAName.Trim());
                        cmd.Parameters.AddWithValue("@taxId",
                            string.IsNullOrWhiteSpace(request.TaxId) ? (object)DBNull.Value : request.TaxId.Trim());
                        cmd.Parameters.AddWithValue("@type", customerType);
                        cmd.Parameters.AddWithValue("@industry",
                            string.IsNullOrWhiteSpace(request.IndustryCode) ? (object)DBNull.Value : request.IndustryCode.Trim());
                        cmd.Parameters.AddWithValue("@naics",
                            string.IsNullOrWhiteSpace(request.NAICSCode) ? (object)DBNull.Value : request.NAICSCode.Trim());
                        cmd.Parameters.AddWithValue("@sic",
                            string.IsNullOrWhiteSpace(request.SICCode) ? (object)DBNull.Value : request.SICCode.Trim());
                        cmd.Parameters.AddWithValue("@revenue",
                            request.AnnualRevenue.HasValue ? (object)request.AnnualRevenue.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@employees",
                            request.EmployeeCount.HasValue ? (object)request.EmployeeCount.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@years",
                            request.YearsInBusiness.HasValue ? (object)request.YearsInBusiness.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@credit",
                            string.IsNullOrWhiteSpace(request.CreditRating) ? (object)DBNull.Value : request.CreditRating.Trim());
                        cmd.Parameters.AddWithValue("@status", statusCode);
                        cmd.Parameters.AddWithValue("@brokerId", (object)brokerId ?? DBNull.Value);
                        customerId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    var hasAddress = !string.IsNullOrWhiteSpace(request.AddressLine1)
                        && !string.IsNullOrWhiteSpace(request.City)
                        && !string.IsNullOrWhiteSpace(request.StateCode)
                        && !string.IsNullOrWhiteSpace(request.PostalCode);

                    if (hasAddress)
                    {
                        using (var addr = new SqlCommand(@"
INSERT INTO dbo.CustomerAddresses
(CustomerId, AddressTypeCode, AddressLine1, AddressLine2, City, StateCode, PostalCode, CountryCode, IsPrimary, CreatedDate)
VALUES
(@customerId, N'Mailing', @line1, @line2, @city, @state, @postal, N'USA', 1, SYSUTCDATETIME());", conn))
                        {
                            addr.Parameters.AddWithValue("@customerId", customerId);
                            addr.Parameters.AddWithValue("@line1", request.AddressLine1.Trim());
                            addr.Parameters.AddWithValue("@line2",
                                string.IsNullOrWhiteSpace(request.AddressLine2) ? (object)DBNull.Value : request.AddressLine2.Trim());
                            addr.Parameters.AddWithValue("@city", request.City.Trim());
                            addr.Parameters.AddWithValue("@state", request.StateCode.Trim().ToUpperInvariant());
                            addr.Parameters.AddWithValue("@postal", request.PostalCode.Trim());
                            addr.ExecuteNonQuery();
                        }
                    }

                    return Ok(new
                    {
                        id = customerId,
                        customerNumber,
                        legalName = request.LegalName.Trim(),
                        customerType = customerType,
                        status = statusCode,
                        primaryBrokerId = brokerId,
                        addressCreated = hasAddress,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateBrowsePolicyRequest
        {
            public int? CustomerId { get; set; }
            public int? BrokerId { get; set; }
            public int? ProductId { get; set; }
            public string StatusCode { get; set; }
            public DateTime? EffectiveDate { get; set; }
            public DateTime? ExpirationDate { get; set; }
            public decimal? WrittenPremium { get; set; }
            public decimal? AnnualPremium { get; set; }
            public string BillingFrequencyCode { get; set; }
            public string CurrencyCode { get; set; }
            public int? UnderwriterId { get; set; }
            public string PolicyNumber { get; set; }
        }

        /// <summary>
        /// Creates a policy in dbo.Policies with a primary named insured.
        /// </summary>
        [HttpPost]
        [Route("policies")]
        [AllowAnonymous]
        public IHttpActionResult CreatePolicy([FromBody] CreateBrowsePolicyRequest request)
        {
            request = request ?? new CreateBrowsePolicyRequest();

            if (!request.CustomerId.HasValue || request.CustomerId.Value <= 0)
            {
                return BadRequest("Customer is required.");
            }

            if (!request.ProductId.HasValue || request.ProductId.Value <= 0)
            {
                return BadRequest("Product is required.");
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    var customerId = request.CustomerId.Value;
                    var productId = request.ProductId.Value;
                    string customerLegalName = null;
                    int? customerBrokerId = null;

                    using (var lookup = new SqlCommand(@"
SELECT LegalName, PrimaryBrokerId
FROM dbo.Customers
WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", customerId);
                        using (var reader = lookup.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return BadRequest("Customer not found.");
                            }
                            customerLegalName = reader.GetString(0);
                            customerBrokerId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1);
                        }
                    }

                    using (var chk = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Products WHERE ProductId = @id;", conn))
                    {
                        chk.Parameters.AddWithValue("@id", productId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                        {
                            return BadRequest("Product not found.");
                        }
                    }

                    int? brokerId = request.BrokerId.HasValue && request.BrokerId.Value > 0
                        ? request.BrokerId
                        : customerBrokerId;

                    if (brokerId.HasValue)
                    {
                        using (var chk = new SqlCommand(
                            "SELECT COUNT(1) FROM dbo.Brokers WHERE BrokerId = @id AND IsDeleted = 0;", conn))
                        {
                            chk.Parameters.AddWithValue("@id", brokerId.Value);
                            if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                            {
                                return BadRequest("Broker not found.");
                            }
                        }
                    }

                    int? underwriterId = request.UnderwriterId.HasValue && request.UnderwriterId.Value > 0
                        ? request.UnderwriterId
                        : null;

                    var effective = request.EffectiveDate.HasValue
                        ? request.EffectiveDate.Value.Date
                        : DateTime.UtcNow.Date;
                    var expiration = request.ExpirationDate.HasValue
                        ? request.ExpirationDate.Value.Date
                        : effective.AddYears(1);
                    if (expiration <= effective)
                    {
                        return BadRequest("Expiration date must be after effective date.");
                    }

                    var written = request.WrittenPremium.GetValueOrDefault(0m);
                    if (written < 0)
                    {
                        return BadRequest("Written premium cannot be negative.");
                    }
                    var annual = request.AnnualPremium.HasValue ? request.AnnualPremium.Value : written;
                    if (annual < 0)
                    {
                        return BadRequest("Annual premium cannot be negative.");
                    }

                    var statusCode = string.IsNullOrWhiteSpace(request.StatusCode)
                        ? "Active"
                        : request.StatusCode.Trim();
                    var billing = string.IsNullOrWhiteSpace(request.BillingFrequencyCode)
                        ? "Annual"
                        : request.BillingFrequencyCode.Trim();
                    var currency = string.IsNullOrWhiteSpace(request.CurrencyCode)
                        ? "USD"
                        : request.CurrencyCode.Trim().ToUpperInvariant();
                    var policyNumber = string.IsNullOrWhiteSpace(request.PolicyNumber)
                        ? "POL-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.PolicyNumber.Trim();

                    int policyId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Policies
(
    PolicyNumber, CustomerId, BrokerId, ProductId, StatusCode,
    EffectiveDate, ExpirationDate, WrittenPremium, AnnualPremium,
    CurrencyCode, BillingFrequencyCode, UnderwriterId, CreatedBy, CreatedDate
)
VALUES
(
    @number, @customerId, @brokerId, @productId, @status,
    @effective, @expiration, @written, @annual,
    @currency, @billing, @underwriterId, 1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", policyNumber);
                        cmd.Parameters.AddWithValue("@customerId", customerId);
                        cmd.Parameters.AddWithValue("@brokerId", (object)brokerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@productId", productId);
                        cmd.Parameters.AddWithValue("@status", statusCode);
                        cmd.Parameters.AddWithValue("@effective", effective);
                        cmd.Parameters.AddWithValue("@expiration", expiration);
                        cmd.Parameters.AddWithValue("@written", written);
                        cmd.Parameters.AddWithValue("@annual", annual);
                        cmd.Parameters.AddWithValue("@currency", currency);
                        cmd.Parameters.AddWithValue("@billing", billing);
                        cmd.Parameters.AddWithValue("@underwriterId", (object)underwriterId ?? DBNull.Value);
                        policyId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var insured = new SqlCommand(@"
INSERT INTO dbo.PolicyInsureds (PolicyId, InsuredName, InsuredTypeCode, IsPrimary)
VALUES (@policyId, @name, N'Named', 1);", conn))
                    {
                        insured.Parameters.AddWithValue("@policyId", policyId);
                        insured.Parameters.AddWithValue("@name", customerLegalName);
                        insured.ExecuteNonQuery();
                    }

                    // Prospect → Active when first policy is written
                    PromoteProspectCustomerToActive(conn, customerId);

                    return Ok(new
                    {
                        id = policyId,
                        policyNumber,
                        status = statusCode,
                        customerId,
                        brokerId,
                        productId,
                        writtenPremium = written,
                        annualPremium = annual,
                        effectiveDate = effective,
                        expirationDate = expiration,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class PolicyRenewRequest
        {
            public DateTime? NewEffectiveDate { get; set; }
            public DateTime? NewExpirationDate { get; set; }
            public decimal? RenewalPremium { get; set; }
        }

        public class PolicyCancelRequest
        {
            public DateTime? CancellationDate { get; set; }
            public string Reason { get; set; }
        }

        public class PolicyEndorseRequest
        {
            public string Description { get; set; }
            public decimal? PremiumChange { get; set; }
            public DateTime? EffectiveDate { get; set; }
            public int? EndorsementTypeId { get; set; }
        }

        [HttpPost]
        [Route("policies/{id:int}/renew")]
        [AllowAnonymous]
        public IHttpActionResult RenewBrowsePolicy(int id, [FromBody] PolicyRenewRequest request)
        {
            request = request ?? new PolicyRenewRequest();
            if (id <= 0) return BadRequest("Invalid policy id.");
            try
            {
                using (var conn = OpenConnection())
                {
                    DateTime oldEff, oldExp;
                    decimal written;
                    string status;
                    if (!TryLoadPolicyTerm(conn, id, out oldEff, out oldExp, out written, out status))
                        return NotFound();

                    var newEff = request.NewEffectiveDate.HasValue ? request.NewEffectiveDate.Value.Date : oldExp;
                    var newExp = request.NewExpirationDate.HasValue ? request.NewExpirationDate.Value.Date : newEff.AddYears(1);
                    if (newExp <= newEff) return BadRequest("New expiration must be after new effective date.");
                    var premium = request.RenewalPremium.HasValue ? request.RenewalPremium.Value : written;

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.Policies
SET EffectiveDate=@eff, ExpirationDate=@exp, WrittenPremium=@prem, AnnualPremium=@prem,
    StatusCode=N'Active', CancellationDate=NULL, ModifiedDate=SYSUTCDATETIME(), ModifiedBy=1
WHERE PolicyId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@eff", newEff);
                        cmd.Parameters.AddWithValue("@exp", newExp);
                        cmd.Parameters.AddWithValue("@prem", premium);
                        cmd.ExecuteNonQuery();
                    }
                    InsertPolicyVersion(conn, id, "Renewal", newEff, newExp, "Policy renewed");
                    return Ok(new { id, status = "Active", effectiveDate = newEff, expirationDate = newExp, writtenPremium = premium });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("policies/{id:int}/cancel")]
        [AllowAnonymous]
        public IHttpActionResult CancelBrowsePolicy(int id, [FromBody] PolicyCancelRequest request)
        {
            request = request ?? new PolicyCancelRequest();
            if (id <= 0) return BadRequest("Invalid policy id.");
            try
            {
                using (var conn = OpenConnection())
                {
                    DateTime oldEff, oldExp;
                    decimal written;
                    string status;
                    if (!TryLoadPolicyTerm(conn, id, out oldEff, out oldExp, out written, out status))
                        return NotFound();
                    var cancelDate = request.CancellationDate.HasValue ? request.CancellationDate.Value.Date : DateTime.UtcNow.Date;
                    var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Cancelled by user" : request.Reason.Trim();

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.Policies
SET StatusCode=N'Cancelled', CancellationDate=@cancel, ModifiedDate=SYSUTCDATETIME(), ModifiedBy=1
WHERE PolicyId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@cancel", cancelDate);
                        cmd.ExecuteNonQuery();
                    }
                    InsertPolicyVersion(conn, id, "Cancellation", oldEff, cancelDate, reason);
                    return Ok(new { id, status = "Cancelled", cancellationDate = cancelDate, reason });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("policies/{id:int}/reinstate")]
        [AllowAnonymous]
        public IHttpActionResult ReinstateBrowsePolicy(int id)
        {
            if (id <= 0) return BadRequest("Invalid policy id.");
            try
            {
                using (var conn = OpenConnection())
                {
                    DateTime oldEff, oldExp;
                    decimal written;
                    string status;
                    if (!TryLoadPolicyTerm(conn, id, out oldEff, out oldExp, out written, out status))
                        return NotFound();
                    if (!string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(status, "Canceled", StringComparison.OrdinalIgnoreCase))
                    {
                        return BadRequest("Only cancelled policies can be reinstated.");
                    }

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.Policies
SET StatusCode=N'Active', CancellationDate=NULL, ModifiedDate=SYSUTCDATETIME(), ModifiedBy=1
WHERE PolicyId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    InsertPolicyVersion(conn, id, "Reinstatement", oldEff, oldExp, "Policy reinstated");
                    return Ok(new { id, status = "Active" });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("policies/{id:int}/endorse")]
        [AllowAnonymous]
        public IHttpActionResult EndorseBrowsePolicy(int id, [FromBody] PolicyEndorseRequest request)
        {
            request = request ?? new PolicyEndorseRequest();
            if (id <= 0) return BadRequest("Invalid policy id.");
            var premiumChange = request.PremiumChange.GetValueOrDefault(0m);
            var description = string.IsNullOrWhiteSpace(request.Description) ? "Mid-term adjustment" : request.Description.Trim();
            var effective = request.EffectiveDate.HasValue ? request.EffectiveDate.Value.Date : DateTime.UtcNow.Date;
            try
            {
                using (var conn = OpenConnection())
                {
                    DateTime oldEff, oldExp;
                    decimal written;
                    string status;
                    int productId = 0;
                    using (var lookup = new SqlCommand(@"
SELECT EffectiveDate, ExpirationDate, WrittenPremium, StatusCode, ProductId
FROM dbo.Policies WHERE PolicyId=@id AND IsDeleted=0;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", id);
                        using (var reader = lookup.ExecuteReader())
                        {
                            if (!reader.Read()) return NotFound();
                            oldEff = reader.GetDateTime(0);
                            oldExp = reader.GetDateTime(1);
                            written = reader.GetDecimal(2);
                            status = reader.GetString(3);
                            productId = reader.GetInt32(4);
                        }
                    }

                    int endorsementTypeId = request.EndorsementTypeId.GetValueOrDefault(0);
                    if (endorsementTypeId <= 0)
                    {
                        using (var et = new SqlCommand(
                            "SELECT TOP 1 EndorsementTypeId FROM dbo.EndorsementTypes WHERE ProductId=@pid AND IsActive=1 ORDER BY EndorsementTypeId;", conn))
                        {
                            et.Parameters.AddWithValue("@pid", productId);
                            var o = et.ExecuteScalar();
                            if (o == null || o == DBNull.Value)
                            {
                                using (var any = new SqlCommand(
                                    "SELECT TOP 1 EndorsementTypeId FROM dbo.EndorsementTypes WHERE IsActive=1 ORDER BY EndorsementTypeId;", conn))
                                {
                                    o = any.ExecuteScalar();
                                }
                            }
                            if (o == null || o == DBNull.Value)
                                return BadRequest("No endorsement types configured.");
                            endorsementTypeId = Convert.ToInt32(o);
                        }
                    }

                    var newWritten = written + premiumChange;
                    if (newWritten < 0) return BadRequest("Resulting premium cannot be negative.");

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.Policies
SET WrittenPremium=@prem, AnnualPremium=@prem, ModifiedDate=SYSUTCDATETIME(), ModifiedBy=1
WHERE PolicyId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@prem", newWritten);
                        cmd.ExecuteNonQuery();
                    }

                    var endoNumber = "END-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
                    using (var endo = new SqlCommand(@"
INSERT INTO dbo.PolicyEndorsements
(PolicyId, EndorsementTypeId, EndorsementNumber, EffectiveDate, PremiumChange, Description, StatusCode, CreatedBy, CreatedDate)
VALUES (@policyId, @typeId, @number, @eff, @change, @desc, N'Issued', 1, SYSUTCDATETIME());", conn))
                    {
                        endo.Parameters.AddWithValue("@policyId", id);
                        endo.Parameters.AddWithValue("@typeId", endorsementTypeId);
                        endo.Parameters.AddWithValue("@number", endoNumber);
                        endo.Parameters.AddWithValue("@eff", effective);
                        endo.Parameters.AddWithValue("@change", premiumChange);
                        endo.Parameters.AddWithValue("@desc", description);
                        endo.ExecuteNonQuery();
                    }

                    InsertPolicyVersion(conn, id, "Endorsement", effective, oldExp, description);
                    return Ok(new
                    {
                        id,
                        endorsementNumber = endoNumber,
                        premiumChange,
                        writtenPremium = newWritten,
                        description
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("policies/compare")]
        [AllowAnonymous]
        public IHttpActionResult ComparePolicies([FromUri] int leftId = 0, [FromUri] int rightId = 0)
        {
            if (leftId <= 0 || rightId <= 0) return BadRequest("leftId and rightId are required.");
            try
            {
                using (var conn = OpenConnection())
                {
                    var left = LoadPolicySummary(conn, leftId);
                    var right = LoadPolicySummary(conn, rightId);
                    if (left == null || right == null) return NotFound();
                    return Ok(new { left, right, generatedAtUtc = DateTime.UtcNow });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static bool TryLoadPolicyTerm(SqlConnection conn, int id, out DateTime effective, out DateTime expiration, out decimal written, out string status)
        {
            effective = default(DateTime);
            expiration = default(DateTime);
            written = 0m;
            status = null;
            using (var lookup = new SqlCommand(@"
SELECT EffectiveDate, ExpirationDate, WrittenPremium, StatusCode
FROM dbo.Policies WHERE PolicyId=@id AND IsDeleted=0;", conn))
            {
                lookup.Parameters.AddWithValue("@id", id);
                using (var reader = lookup.ExecuteReader())
                {
                    if (!reader.Read()) return false;
                    effective = reader.GetDateTime(0);
                    expiration = reader.GetDateTime(1);
                    written = reader.GetDecimal(2);
                    status = reader.GetString(3);
                    return true;
                }
            }
        }

        private static void InsertPolicyVersion(SqlConnection conn, int policyId, string versionType, DateTime effective, DateTime expiration, string description)
        {
            int nextVersion = 1;
            using (var ver = new SqlCommand(
                "SELECT ISNULL(MAX(VersionNumber), 0) + 1 FROM dbo.PolicyVersions WHERE PolicyId=@id;", conn))
            {
                ver.Parameters.AddWithValue("@id", policyId);
                nextVersion = Convert.ToInt32(ver.ExecuteScalar());
            }
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.PolicyVersions
(PolicyId, VersionNumber, VersionTypeCode, EffectiveDate, ExpirationDate, ChangeDescription, CreatedBy, CreatedDate)
VALUES (@policyId, @num, @type, @eff, @exp, @desc, 1, SYSUTCDATETIME());", conn))
            {
                cmd.Parameters.AddWithValue("@policyId", policyId);
                cmd.Parameters.AddWithValue("@num", nextVersion);
                cmd.Parameters.AddWithValue("@type", versionType);
                cmd.Parameters.AddWithValue("@eff", effective);
                cmd.Parameters.AddWithValue("@exp", expiration);
                cmd.Parameters.AddWithValue("@desc", description ?? "");
                cmd.ExecuteNonQuery();
            }
        }

        private static object LoadPolicySummary(SqlConnection conn, int id)
        {
            using (var cmd = new SqlCommand(@"
SELECT p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.ExpirationDate,
       p.WrittenPremium, p.AnnualPremium, p.BillingFrequencyCode, p.CurrencyCode,
       c.LegalName, pr.ProductName, pr.ProductCode,
       ISNULL(b.LegalName, N'—') AS BrokerName
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
INNER JOIN dbo.Products pr ON pr.ProductId = p.ProductId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.PolicyId=@id AND p.IsDeleted=0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new
                    {
                        id = reader.GetInt32(0),
                        policyNumber = reader.GetString(1),
                        status = reader.GetString(2),
                        effectiveDate = reader.GetDateTime(3),
                        expirationDate = reader.GetDateTime(4),
                        writtenPremium = reader.GetDecimal(5),
                        annualPremium = reader.GetDecimal(6),
                        billingFrequency = reader.GetString(7),
                        currencyCode = reader.GetString(8),
                        customerName = reader.GetString(9),
                        productName = reader.GetString(10),
                        productCode = reader.GetString(11),
                        brokerName = reader.GetString(12)
                    };
                }
            }
        }

        [HttpGet]
        [Route("products")]
        [AllowAnonymous]
        public IHttpActionResult GetProducts()
        {
            var items = new List<object>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT ProductId, ProductCode, ProductName, LineOfBusinessCode, ProductTypeCode
FROM dbo.Products
WHERE IsActive = 1
ORDER BY ProductName;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new
                        {
                            id = reader.GetInt32(0),
                            productCode = reader.GetString(1),
                            productName = reader.GetString(2),
                            lineOfBusiness = reader.GetString(3),
                            productType = reader.GetString(4)
                        });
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
        [Route("workflow/assignees")]
        [AllowAnonymous]
        public IHttpActionResult GetWorkflowAssignees()
        {
            var items = new List<object>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50 UserId, DisplayName, Email, ISNULL(DepartmentCode, N'') AS DepartmentCode
FROM dbo.Users
WHERE IsActive = 1 AND IsDeleted = 0
ORDER BY DisplayName;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new
                        {
                            id = reader.GetInt32(0),
                            displayName = reader.GetString(1),
                            email = reader.GetString(2),
                            department = reader.GetString(3)
                        });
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
        [Route("workflow/tasks")]
        [AllowAnonymous]
        public IHttpActionResult GetWorkflowTasks(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var open = 0;
            var overdue = 0;
            var completed = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode IN (N'Pending', N'InProgress', N'Assigned') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Pending', N'InProgress', N'Assigned')
              AND DueDate IS NOT NULL AND DueDate < SYSUTCDATETIME() THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode = N'Completed' THEN 1 ELSE 0 END)
FROM dbo.WorkflowTasks;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            open = GetInt(r, 1);
                            overdue = GetInt(r, 2);
                            completed = GetInt(r, 3);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
LEFT JOIN dbo.WorkflowAssignments a ON a.WorkflowTaskId = t.WorkflowTaskId AND a.IsActive = 1
LEFT JOIN dbo.Users u ON u.UserId = a.AssignedToUserId
WHERE (@status IS NULL OR @status = N'ALL' OR t.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR t.TaskCode LIKE N'%' + @q + N'%'
        OR t.TaskName LIKE N'%' + @q + N'%'
        OR i.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    t.WorkflowTaskId, t.TaskCode, t.TaskName, t.StatusCode, t.PriorityCode,
    t.DueDate, t.CreatedDate, i.EntityType, i.EntityId, u.DisplayName,
    CASE WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() AND t.StatusCode <> N'Completed'
         THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsOverdue
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
LEFT JOIN dbo.WorkflowAssignments a ON a.WorkflowTaskId = t.WorkflowTaskId AND a.IsActive = 1
LEFT JOIN dbo.Users u ON u.UserId = a.AssignedToUserId
WHERE (@status IS NULL OR @status = N'ALL' OR t.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR t.TaskCode LIKE N'%' + @q + N'%'
        OR t.TaskName LIKE N'%' + @q + N'%'
        OR i.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY
    CASE WHEN t.StatusCode = N'Completed' THEN 1 ELSE 0 END,
    CASE WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() THEN 0 ELSE 1 END,
    t.DueDate ASC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    taskCode = reader.GetString(1),
                                    taskName = reader.GetString(2),
                                    status = reader.GetString(3),
                                    priority = reader.GetString(4),
                                    dueDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                    createdDate = reader.GetDateTime(6),
                                    entityType = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    entityId = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                                    assignedTo = reader.IsDBNull(9) ? null : reader.GetString(9),
                                    isOverdue = !reader.IsDBNull(10) && reader.GetBoolean(10)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // demo fallback handled by empty UI + error
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalTasks = total, open, overdue, completed },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("workflow/sla")]
        [AllowAnonymous]
        public IHttpActionResult GetWorkflowSla(
            [FromUri] string q = null,
            [FromUri] string bucket = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var open = 0;
            var overdue = 0;
            var dueToday = 0;
            var dueSoon = 0;
            var onTrack = 0;
            var bucketFilter = string.IsNullOrWhiteSpace(bucket) || string.Equals(bucket, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : bucket.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN DueDate IS NOT NULL AND DueDate < SYSUTCDATETIME() THEN 1 ELSE 0 END),
    SUM(CASE WHEN DueDate IS NOT NULL
              AND DueDate >= SYSUTCDATETIME()
              AND CAST(DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) THEN 1 ELSE 0 END),
    SUM(CASE WHEN DueDate IS NOT NULL
              AND CAST(DueDate AS DATE) > CAST(SYSUTCDATETIME() AS DATE)
              AND DueDate <= DATEADD(HOUR, 48, SYSUTCDATETIME()) THEN 1 ELSE 0 END),
    SUM(CASE WHEN DueDate IS NULL OR DueDate > DATEADD(HOUR, 48, SYSUTCDATETIME()) THEN 1 ELSE 0 END)
FROM dbo.WorkflowTasks
WHERE StatusCode IN (N'Pending', N'InProgress', N'Assigned');", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            open = GetInt(r, 0);
                            overdue = GetInt(r, 1);
                            dueToday = GetInt(r, 2);
                            dueSoon = GetInt(r, 3);
                            onTrack = GetInt(r, 4);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
LEFT JOIN dbo.WorkflowAssignments a ON a.WorkflowTaskId = t.WorkflowTaskId AND a.IsActive = 1
LEFT JOIN dbo.Users u ON u.UserId = a.AssignedToUserId
WHERE t.StatusCode IN (N'Pending', N'InProgress', N'Assigned')
  AND (
        @bucket IS NULL
        OR (@bucket = N'Overdue' AND t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME())
        OR (@bucket = N'DueToday' AND t.DueDate IS NOT NULL AND t.DueDate >= SYSUTCDATETIME()
            AND CAST(t.DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE))
        OR (@bucket = N'DueSoon' AND t.DueDate IS NOT NULL
            AND CAST(t.DueDate AS DATE) > CAST(SYSUTCDATETIME() AS DATE)
            AND t.DueDate <= DATEADD(HOUR, 48, SYSUTCDATETIME()))
        OR (@bucket = N'OnTrack' AND (t.DueDate IS NULL OR t.DueDate > DATEADD(HOUR, 48, SYSUTCDATETIME())))
      )
  AND (
        @q IS NULL OR @q = N''
        OR t.TaskCode LIKE N'%' + @q + N'%'
        OR t.TaskName LIKE N'%' + @q + N'%'
        OR i.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    t.WorkflowTaskId, t.TaskCode, t.TaskName, t.StatusCode, t.PriorityCode,
    t.DueDate, t.CreatedDate, i.EntityType, i.EntityId, u.DisplayName,
    CASE
        WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() THEN N'Overdue'
        WHEN t.DueDate IS NOT NULL AND t.DueDate >= SYSUTCDATETIME()
             AND CAST(t.DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) THEN N'DueToday'
        WHEN t.DueDate IS NOT NULL AND CAST(t.DueDate AS DATE) > CAST(SYSUTCDATETIME() AS DATE)
             AND t.DueDate <= DATEADD(HOUR, 48, SYSUTCDATETIME()) THEN N'DueSoon'
        ELSE N'OnTrack'
    END AS SlaBucket,
    CASE WHEN t.DueDate IS NOT NULL
         THEN CAST(DATEDIFF(MINUTE, SYSUTCDATETIME(), t.DueDate) AS INT)
         ELSE NULL END AS MinutesToDue
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
LEFT JOIN dbo.WorkflowAssignments a ON a.WorkflowTaskId = t.WorkflowTaskId AND a.IsActive = 1
LEFT JOIN dbo.Users u ON u.UserId = a.AssignedToUserId
WHERE t.StatusCode IN (N'Pending', N'InProgress', N'Assigned')
  AND (
        @bucket IS NULL
        OR (@bucket = N'Overdue' AND t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME())
        OR (@bucket = N'DueToday' AND t.DueDate IS NOT NULL AND t.DueDate >= SYSUTCDATETIME()
            AND CAST(t.DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE))
        OR (@bucket = N'DueSoon' AND t.DueDate IS NOT NULL
            AND CAST(t.DueDate AS DATE) > CAST(SYSUTCDATETIME() AS DATE)
            AND t.DueDate <= DATEADD(HOUR, 48, SYSUTCDATETIME()))
        OR (@bucket = N'OnTrack' AND (t.DueDate IS NULL OR t.DueDate > DATEADD(HOUR, 48, SYSUTCDATETIME())))
      )
  AND (
        @q IS NULL OR @q = N''
        OR t.TaskCode LIKE N'%' + @q + N'%'
        OR t.TaskName LIKE N'%' + @q + N'%'
        OR i.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY
    CASE
        WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() THEN 0
        WHEN t.DueDate IS NOT NULL AND CAST(t.DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) THEN 1
        WHEN t.DueDate IS NOT NULL AND t.DueDate <= DATEADD(HOUR, 48, SYSUTCDATETIME()) THEN 2
        ELSE 3
    END,
    t.DueDate ASC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@bucket", (object)bucketFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                var minutesToDue = reader.IsDBNull(11) ? (int?)null : Convert.ToInt32(reader.GetValue(11));
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    taskCode = reader.GetString(1),
                                    taskName = reader.GetString(2),
                                    status = reader.GetString(3),
                                    priority = reader.GetString(4),
                                    dueDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                    createdDate = reader.GetDateTime(6),
                                    entityType = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    entityId = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                                    assignedTo = reader.IsDBNull(9) ? null : reader.GetString(9),
                                    slaBucket = reader.GetString(10),
                                    minutesToDue,
                                    isOverdue = string.Equals(reader.GetString(10), "Overdue", StringComparison.OrdinalIgnoreCase)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { open, overdue, dueToday, dueSoon, onTrack },
                buckets = new[]
                {
                    new { code = "Overdue", label = "Overdue", count = overdue },
                    new { code = "DueToday", label = "Due today", count = dueToday },
                    new { code = "DueSoon", label = "Due in 48h", count = dueSoon },
                    new { code = "OnTrack", label = "On track", count = onTrack }
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("workflow/definitions")]
        [AllowAnonymous]
        public IHttpActionResult GetWorkflowDefinitions(
            [FromUri] string q = null,
            [FromUri] string entityType = null,
            [FromUri] string status = null)
        {
            var items = new List<object>();
            var entityTypes = new List<object>();
            var total = 0;
            var active = 0;
            var inactive = 0;
            var entityFilter = string.IsNullOrWhiteSpace(entityType) || string.Equals(entityType, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : entityType.Trim();
            var statusFilter = string.IsNullOrWhiteSpace(status) || string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : status.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END),
    SUM(CASE WHEN IsActive = 0 THEN 1 ELSE 0 END)
FROM dbo.WorkflowDefinitions;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            active = GetInt(r, 1);
                            inactive = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT EntityType, COUNT(*) AS Cnt
FROM dbo.WorkflowDefinitions
GROUP BY EntityType
ORDER BY EntityType;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            entityTypes.Add(new
                            {
                                code = reader.GetString(0),
                                count = Convert.ToInt32(reader.GetValue(1))
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT
    d.WorkflowDefinitionId, d.WorkflowCode, d.WorkflowName, d.EntityType,
    d.Version, d.IsActive, d.DefinitionJson, d.CreatedDate,
    (SELECT COUNT(*) FROM dbo.WorkflowInstances i WHERE i.WorkflowDefinitionId = d.WorkflowDefinitionId) AS InstanceCount,
    (SELECT COUNT(*)
     FROM dbo.WorkflowTasks t
     INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
     WHERE i.WorkflowDefinitionId = d.WorkflowDefinitionId
       AND t.StatusCode IN (N'Pending', N'InProgress', N'Assigned')) AS OpenTaskCount
FROM dbo.WorkflowDefinitions d
WHERE (@entityType IS NULL OR d.EntityType = @entityType)
  AND (
        @status IS NULL
        OR (@status = N'Active' AND d.IsActive = 1)
        OR (@status = N'Inactive' AND d.IsActive = 0)
      )
  AND (
        @q IS NULL OR @q = N''
        OR d.WorkflowCode LIKE N'%' + @q + N'%'
        OR d.WorkflowName LIKE N'%' + @q + N'%'
        OR d.EntityType LIKE N'%' + @q + N'%'
      )
ORDER BY d.WorkflowCode, d.Version DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@entityType", (object)entityFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@status", (object)statusFilter ?? DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var json = reader.IsDBNull(6) ? null : reader.GetString(6);
                                var steps = ParseWorkflowSteps(json);
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    workflowCode = reader.GetString(1),
                                    workflowName = reader.GetString(2),
                                    entityType = reader.GetString(3),
                                    version = reader.GetInt32(4),
                                    isActive = !reader.IsDBNull(5) && reader.GetBoolean(5),
                                    status = (!reader.IsDBNull(5) && reader.GetBoolean(5)) ? "Active" : "Inactive",
                                    definitionJson = json,
                                    steps,
                                    stepCount = steps.Count,
                                    createdDate = reader.GetDateTime(7),
                                    instanceCount = Convert.ToInt32(reader.GetValue(8)),
                                    openTaskCount = Convert.ToInt32(reader.GetValue(9))
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                total = items.Count,
                stats = new { definitionCount = total, active, inactive },
                entityTypes,
                readOnly = true,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("reports")]
        [AllowAnonymous]
        public IHttpActionResult GetReportsCatalog([FromUri] string q = null)
        {
            var catalog = new List<object>
            {
                new { id = "rpt-premium-summary", name = "Premium Summary", category = "Operational", description = "Written premium by status from Policies", status = "Active" },
                new { id = "rpt-claims-loss-ratio", name = "Claims Loss Ratio", category = "Claims", description = "Open vs closed claims and incurred totals", status = "Active" },
                new { id = "rpt-policy-counts", name = "Policy Counts", category = "Operational", description = "Policy counts by status", status = "Active" },
                new { id = "rpt-ar-aging", name = "AR Aging", category = "Billing", description = "Outstanding invoice balances", status = "Active" },
                new { id = "rpt-uw-queue", name = "Underwriting Queue", category = "Underwriting", description = "Submission status distribution", status = "Active" },
                new { id = "rpt-audit-trail", name = "Audit Trail Summary", category = "Compliance", description = "Recent audit activity by action", status = "Active" },
                new { id = "rpt-compliance-login-failures", name = "Login Failures & Lockouts", category = "Compliance", description = "Failed and locked authentication attempts", status = "Active" },
                new { id = "rpt-compliance-role-permissions", name = "Role Permission Grants", category = "Compliance", description = "Current role–permission grant inventory", status = "Active" },
                new { id = "rpt-compliance-doc-approvals", name = "Document Approvals", category = "Compliance", description = "Document approval and rejection decisions", status = "Active" }
            };

            var items = catalog;
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                items = catalog.Where(x =>
                {
                    dynamic d = x;
                    string name = d.name;
                    string category = d.category;
                    string description = d.description;
                    return (name != null && name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (category != null && category.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (description != null && description.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
                }).ToList();
            }

            // Live KPI snapshot for the catalog header
            var activePolicies = 0;
            var openClaims = 0;
            var openInvoices = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT
    (SELECT COUNT(*) FROM dbo.Policies WHERE IsDeleted = 0 AND StatusCode = N'Active'),
    (SELECT COUNT(*) FROM dbo.Claims WHERE IsDeleted = 0 AND ClaimStatusCode = N'Open'),
    (SELECT COUNT(*) FROM dbo.Invoices WHERE StatusCode IN (N'Open', N'Sent', N'Partial') AND (TotalAmount - AmountPaid) > 0);", conn))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        activePolicies = GetInt(r, 0);
                        openClaims = GetInt(r, 1);
                        openInvoices = GetInt(r, 2);
                    }
                }
            }
            catch
            {
                // ignore KPI failure
            }

            return Ok(new
            {
                items,
                total = items.Count,
                stats = new { activePolicies, openClaims, openInvoices, reportCount = catalog.Count },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("reports/scheduled")]
        [AllowAnonymous]
        public IHttpActionResult GetScheduledReports(
            [FromUri] string q = null,
            [FromUri] string frequency = null,
            [FromUri] string active = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var activeCount = 0;
            var paused = 0;
            var frequencyFilter = string.IsNullOrWhiteSpace(frequency) || string.Equals(frequency, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : frequency.Trim();
            bool? activeFilter = null;
            if (!string.IsNullOrWhiteSpace(active) && !string.Equals(active, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(active, "1", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "true", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "active", StringComparison.OrdinalIgnoreCase))
                    activeFilter = true;
                else if (string.Equals(active, "0", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "false", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "inactive", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "paused", StringComparison.OrdinalIgnoreCase))
                    activeFilter = false;
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END),
    SUM(CASE WHEN IsActive = 0 THEN 1 ELSE 0 END)
FROM app.ScheduledReports;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            activeCount = GetInt(r, 1);
                            paused = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM app.ScheduledReports s
WHERE (@frequency IS NULL OR s.FrequencyCode = @frequency)
  AND (@active IS NULL OR s.IsActive = @active)
  AND (
        @q IS NULL OR @q = N''
        OR s.ScheduleName LIKE N'%' + @q + N'%'
        OR s.ReportId LIKE N'%' + @q + N'%'
        OR s.ReportName LIKE N'%' + @q + N'%'
        OR ISNULL(s.Recipients, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    s.ScheduleId, s.ScheduleName, s.ReportId, s.ReportName, s.FrequencyCode,
    s.Recipients, s.IsActive, s.NextRunDate, s.LastRunDate, s.CreatedBy, s.CreatedDate, s.ModifiedDate
FROM app.ScheduledReports s
WHERE (@frequency IS NULL OR s.FrequencyCode = @frequency)
  AND (@active IS NULL OR s.IsActive = @active)
  AND (
        @q IS NULL OR @q = N''
        OR s.ScheduleName LIKE N'%' + @q + N'%'
        OR s.ReportId LIKE N'%' + @q + N'%'
        OR s.ReportName LIKE N'%' + @q + N'%'
        OR ISNULL(s.Recipients, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY s.IsActive DESC, ISNULL(s.NextRunDate, '9999-12-31'), s.ScheduleName
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@frequency", (object)frequencyFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@active", activeFilter.HasValue ? (object)activeFilter.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    name = reader.GetString(1),
                                    reportId = reader.GetString(2),
                                    reportName = reader.GetString(3),
                                    frequency = reader.GetString(4),
                                    recipients = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    isActive = !reader.IsDBNull(6) && reader.GetBoolean(6),
                                    nextRunDate = reader.IsDBNull(7) ? (DateTime?)null : reader.GetDateTime(7),
                                    lastRunDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                                    createdBy = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9),
                                    createdDate = reader.GetDateTime(10),
                                    modifiedDate = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty (table may not exist until seed)
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalSchedules = total, active = activeCount, paused },
                catalog = new[]
                {
                    new { id = "rpt-premium-summary", name = "Premium Summary" },
                    new { id = "rpt-claims-loss-ratio", name = "Claims Loss Ratio" },
                    new { id = "rpt-policy-counts", name = "Policy Counts" },
                    new { id = "rpt-ar-aging", name = "AR Aging" },
                    new { id = "rpt-uw-queue", name = "Underwriting Queue" },
                    new { id = "rpt-audit-trail", name = "Audit Trail Summary" },
                    new { id = "rpt-compliance-login-failures", name = "Login Failures & Lockouts" },
                    new { id = "rpt-compliance-role-permissions", name = "Role Permission Grants" },
                    new { id = "rpt-compliance-doc-approvals", name = "Document Approvals" }
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("reports/scheduled")]
        [AllowAnonymous]
        public IHttpActionResult CreateScheduledReport([FromBody] ScheduledReportRequest request)
        {
            request = request ?? new ScheduledReportRequest();
            var name = (request.Name ?? string.Empty).Trim();
            var reportId = (request.ReportId ?? string.Empty).Trim();
            var reportName = (request.ReportName ?? string.Empty).Trim();
            var frequency = string.IsNullOrWhiteSpace(request.Frequency) ? "Weekly" : request.Frequency.Trim();
            var recipients = string.IsNullOrWhiteSpace(request.Recipients) ? null : request.Recipients.Trim();

            if (string.IsNullOrEmpty(name))
                return BadRequest("Schedule name is required.");
            if (string.IsNullOrEmpty(reportId))
                return BadRequest("Report id is required.");
            if (string.IsNullOrEmpty(reportName))
                reportName = reportId;

            DateTime? nextRun = request.NextRunDate;
            if (!nextRun.HasValue)
            {
                var today = DateTime.UtcNow.Date;
                if (string.Equals(frequency, "Daily", StringComparison.OrdinalIgnoreCase))
                    nextRun = today.AddDays(1);
                else if (string.Equals(frequency, "Monthly", StringComparison.OrdinalIgnoreCase))
                    nextRun = new DateTime(today.Year, today.Month, 1).AddMonths(1);
                else
                    nextRun = today.AddDays(7);
            }

            var id = 0;
            try
            {
                using (var conn = OpenConnection())
                {
                    var userId = request.CreatedBy.GetValueOrDefault();
                    if (userId <= 0)
                    {
                        userId = ScalarInt(conn, "SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId");
                        if (userId <= 0) userId = 1;
                    }

                    using (var cmd = new SqlCommand(@"
INSERT INTO app.ScheduledReports
    (ScheduleName, ReportId, ReportName, FrequencyCode, Recipients, IsActive, NextRunDate, CreatedBy, CreatedDate)
VALUES
    (@name, @reportId, @reportName, @frequency, @recipients, @isActive, @nextRun, @createdBy, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@reportId", reportId);
                        cmd.Parameters.AddWithValue("@reportName", reportName);
                        cmd.Parameters.AddWithValue("@frequency", frequency);
                        cmd.Parameters.AddWithValue("@recipients", (object)recipients ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@isActive", request.IsActive);
                        cmd.Parameters.AddWithValue("@nextRun", (object)nextRun ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@createdBy", userId);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new
            {
                id,
                name,
                reportId,
                reportName,
                frequency,
                recipients,
                isActive = request.IsActive,
                nextRunDate = nextRun
            });
        }

        [HttpPut]
        [Route("reports/scheduled/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult UpdateScheduledReport(int id, [FromBody] ScheduledReportRequest request)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            request = request ?? new ScheduledReportRequest();
            var name = (request.Name ?? string.Empty).Trim();
            var reportId = (request.ReportId ?? string.Empty).Trim();
            var reportName = (request.ReportName ?? string.Empty).Trim();
            var frequency = string.IsNullOrWhiteSpace(request.Frequency) ? "Weekly" : request.Frequency.Trim();
            var recipients = string.IsNullOrWhiteSpace(request.Recipients) ? null : request.Recipients.Trim();

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(reportId))
                return BadRequest("Schedule name and report id are required.");
            if (string.IsNullOrEmpty(reportName))
                reportName = reportId;

            var updated = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE app.ScheduledReports
SET ScheduleName = @name,
    ReportId = @reportId,
    ReportName = @reportName,
    FrequencyCode = @frequency,
    Recipients = @recipients,
    IsActive = @isActive,
    NextRunDate = @nextRun,
    ModifiedDate = SYSUTCDATETIME()
WHERE ScheduleId = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@reportId", reportId);
                    cmd.Parameters.AddWithValue("@reportName", reportName);
                    cmd.Parameters.AddWithValue("@frequency", frequency);
                    cmd.Parameters.AddWithValue("@recipients", (object)recipients ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@isActive", request.IsActive);
                    cmd.Parameters.AddWithValue("@nextRun", request.NextRunDate.HasValue ? (object)request.NextRunDate.Value : DBNull.Value);
                    updated = cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            if (updated == 0) return NotFound();
            return Ok(new { id, name, reportId, reportName, frequency, recipients, isActive = request.IsActive, updated = true });
        }

        [HttpDelete]
        [Route("reports/scheduled/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult DeleteScheduledReport(int id)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            var deleted = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand("DELETE FROM app.ScheduledReports WHERE ScheduleId = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    deleted = cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                return Ok(new { id, deleted = false, source = "demo" });
            }

            if (deleted == 0) return NotFound();
            return Ok(new { id, deleted = true });
        }

        public class ScheduledReportRequest
        {
            public string Name { get; set; }
            public string ReportId { get; set; }
            public string ReportName { get; set; }
            public string Frequency { get; set; }
            public string Recipients { get; set; }
            public bool IsActive { get; set; }
            public DateTime? NextRunDate { get; set; }
            public int? CreatedBy { get; set; }
        }

        [HttpGet]
        [Route("reports/{reportId}")]
        [AllowAnonymous]
        public IHttpActionResult GetReportDetail(string reportId)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    if (string.Equals(reportId, "rpt-premium-summary", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(reportId, "rpt-policy-counts", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*) AS Cnt, ISNULL(SUM(WrittenPremium), 0) AS Premium
FROM dbo.Policies WHERE IsDeleted = 0
GROUP BY StatusCode ORDER BY Cnt DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new { status = r.GetString(0), count = Convert.ToInt32(r.GetValue(1)), writtenPremium = r.GetDecimal(2) });
                            }
                        }
                        return Ok(new { reportId, title = "Policy / Premium Summary", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-claims-loss-ratio", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT ClaimStatusCode, COUNT(*) AS Cnt, ISNULL(SUM(TotalIncurred), 0) AS Incurred
FROM dbo.Claims WHERE IsDeleted = 0
GROUP BY ClaimStatusCode ORDER BY Cnt DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new { status = r.GetString(0), count = Convert.ToInt32(r.GetValue(1)), totalIncurred = r.GetDecimal(2) });
                            }
                        }
                        return Ok(new { reportId, title = "Claims Summary", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-ar-aging", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*) AS Cnt, ISNULL(SUM(TotalAmount - AmountPaid), 0) AS Balance
FROM dbo.Invoices
GROUP BY StatusCode ORDER BY Balance DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new { status = r.GetString(0), count = Convert.ToInt32(r.GetValue(1)), balanceDue = r.GetDecimal(2) });
                            }
                        }
                        return Ok(new { reportId, title = "AR / Invoice Summary", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-uw-queue", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*) AS Cnt
FROM dbo.Submissions
GROUP BY StatusCode ORDER BY Cnt DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new { status = r.GetString(0), count = Convert.ToInt32(r.GetValue(1)) });
                            }
                        }
                        return Ok(new { reportId, title = "Underwriting Queue", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-audit-trail", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT TOP 20 ActionCode, COUNT(*) AS Cnt, MAX(ChangedDate) AS LastChange
FROM audit.AuditLogs
GROUP BY ActionCode ORDER BY Cnt DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new { action = r.GetString(0), count = Convert.ToInt32(r.GetValue(1)), lastChange = r.GetDateTime(2) });
                            }
                        }
                        return Ok(new { reportId, title = "Audit Trail Summary", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-compliance-login-failures", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT TOP 100
    h.LoginHistoryId, h.UserName, u.DisplayName, h.LoginDate, h.IpAddress,
    h.LoginResult, h.FailureReason
FROM dbo.LoginHistory h
LEFT JOIN dbo.Users u ON u.UserId = h.UserId
WHERE h.LoginResult IN (N'Failed', N'Locked')
ORDER BY h.LoginDate DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new
                                {
                                    id = Convert.ToInt64(r.GetValue(0)),
                                    userName = r.GetString(1),
                                    displayName = r.IsDBNull(2) ? null : r.GetString(2),
                                    loginDate = r.GetDateTime(3),
                                    ipAddress = r.IsDBNull(4) ? null : r.GetString(4),
                                    loginResult = r.GetString(5),
                                    failureReason = r.IsDBNull(6) ? null : r.GetString(6)
                                });
                            }
                        }
                        return Ok(new { reportId, title = "Login Failures & Lockouts", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-compliance-role-permissions", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT
    r.RoleCode, r.RoleName, p.PermissionCode, p.PermissionName,
    ISNULL(p.ModuleCode, N'Other') AS ModuleCode, rp.GrantedDate
FROM dbo.RolePermissions rp
INNER JOIN dbo.Roles r ON r.RoleId = rp.RoleId
INNER JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
WHERE r.IsActive = 1
ORDER BY r.RoleCode, p.ModuleCode, p.PermissionCode;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new
                                {
                                    roleCode = r.GetString(0),
                                    roleName = r.GetString(1),
                                    permissionCode = r.GetString(2),
                                    permissionName = r.GetString(3),
                                    moduleCode = r.GetString(4),
                                    grantedDate = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5)
                                });
                            }
                        }
                        return Ok(new { reportId, title = "Role Permission Grants", rows, generatedAtUtc = DateTime.UtcNow });
                    }

                    if (string.Equals(reportId, "rpt-compliance-doc-approvals", StringComparison.OrdinalIgnoreCase))
                    {
                        var rows = new List<object>();
                        using (var cmd = new SqlCommand(@"
SELECT
    da.DocumentApprovalId, da.DocumentId, d.Title, d.FileName,
    da.StatusCode, da.DecisionNotes, da.DecisionDate, da.CreatedDate,
    u.DisplayName AS DecidedByName
FROM dbo.DocumentApprovals da
INNER JOIN dbo.Documents d ON d.DocumentId = da.DocumentId
LEFT JOIN dbo.Users u ON u.UserId = da.DecidedBy
ORDER BY ISNULL(da.DecisionDate, da.CreatedDate) DESC;", conn))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                rows.Add(new
                                {
                                    id = r.GetInt32(0),
                                    documentId = r.GetInt32(1),
                                    title = r.IsDBNull(2) ? null : r.GetString(2),
                                    fileName = r.IsDBNull(3) ? null : r.GetString(3),
                                    status = r.GetString(4),
                                    notes = r.IsDBNull(5) ? null : r.GetString(5),
                                    decisionDate = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6),
                                    createdDate = r.GetDateTime(7),
                                    decidedBy = r.IsDBNull(8) ? null : r.GetString(8)
                                });
                            }
                        }
                        return Ok(new { reportId, title = "Document Approvals", rows, generatedAtUtc = DateTime.UtcNow });
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return NotFound();
        }

        [HttpGet]
        [Route("compliance/reports")]
        [AllowAnonymous]
        public IHttpActionResult GetComplianceReportsCatalog()
        {
            var catalog = new List<object>
            {
                new { id = "rpt-compliance-login-failures", name = "Login Failures & Lockouts", category = "Compliance", description = "Failed and locked authentication attempts from LoginHistory", status = "Active" },
                new { id = "rpt-compliance-role-permissions", name = "Role Permission Grants", category = "Compliance", description = "Current role–permission grant inventory (not a change log)", status = "Active" },
                new { id = "rpt-compliance-doc-approvals", name = "Document Approvals", category = "Compliance", description = "Document approval and rejection decisions", status = "Active" },
                new { id = "rpt-audit-trail", name = "Audit Trail Summary", category = "Compliance", description = "Recent audit activity by action", status = "Active" }
            };

            return Ok(new
            {
                items = catalog,
                total = catalog.Count,
                stats = new { reportCount = catalog.Count },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("audit")]
        [AllowAnonymous]
        public IHttpActionResult GetAuditLogs(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var inserts = 0;
            var updates = 0;
            var deletes = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN ActionCode IN (N'INSERT', N'I', N'Create') THEN 1 ELSE 0 END),
    SUM(CASE WHEN ActionCode IN (N'UPDATE', N'U', N'Modify') THEN 1 ELSE 0 END),
    SUM(CASE WHEN ActionCode IN (N'DELETE', N'D', N'Remove') THEN 1 ELSE 0 END)
FROM audit.AuditLogs;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            inserts = GetInt(r, 1);
                            updates = GetInt(r, 2);
                            deletes = GetInt(r, 3);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM audit.AuditLogs a
LEFT JOIN dbo.Users u ON u.UserId = a.ChangedBy
WHERE (@status IS NULL OR @status = N'ALL' OR a.ActionCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR a.TableName LIKE N'%' + @q + N'%'
        OR a.ActionCode LIKE N'%' + @q + N'%'
        OR CAST(a.RecordId AS NVARCHAR(20)) LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    a.AuditLogId, a.TableName, a.RecordId, a.ActionCode, a.ChangedDate,
    a.IpAddress, u.DisplayName AS ChangedByName
FROM audit.AuditLogs a
LEFT JOIN dbo.Users u ON u.UserId = a.ChangedBy
WHERE (@status IS NULL OR @status = N'ALL' OR a.ActionCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR a.TableName LIKE N'%' + @q + N'%'
        OR a.ActionCode LIKE N'%' + @q + N'%'
        OR CAST(a.RecordId AS NVARCHAR(20)) LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY a.ChangedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = Convert.ToInt64(reader.GetValue(0)),
                                    tableName = reader.GetString(1),
                                    recordId = reader.GetInt32(2),
                                    action = reader.GetString(3),
                                    changedDate = reader.GetDateTime(4),
                                    ipAddress = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    changedBy = reader.IsDBNull(6) ? null : reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalEvents = total, inserts, updates, deletes },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("login-history")]
        [AllowAnonymous]
        public IHttpActionResult GetLoginHistory(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var globalTotal = 0;
            var success = 0;
            var failed = 0;
            var locked = 0;
            var mfaRequired = 0;
            var byDay = new List<object>();
            var topUsers = new List<object>();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN LoginResult = N'Success' THEN 1 ELSE 0 END),
    SUM(CASE WHEN LoginResult = N'Failed' THEN 1 ELSE 0 END),
    SUM(CASE WHEN LoginResult = N'Locked' THEN 1 ELSE 0 END),
    SUM(CASE WHEN LoginResult = N'MfaRequired' THEN 1 ELSE 0 END)
FROM dbo.LoginHistory;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            globalTotal = GetInt(r, 0);
                            success = GetInt(r, 1);
                            failed = GetInt(r, 2);
                            locked = GetInt(r, 3);
                            mfaRequired = GetInt(r, 4);
                        }
                    }

                    using (var dayCmd = new SqlCommand(@"
SELECT
    CONVERT(date, LoginDate) AS DayUtc,
    SUM(CASE WHEN LoginResult = N'Success' THEN 1 ELSE 0 END) AS SuccessCount,
    SUM(CASE WHEN LoginResult = N'Failed' THEN 1 ELSE 0 END) AS FailedCount,
    SUM(CASE WHEN LoginResult NOT IN (N'Success', N'Failed') THEN 1 ELSE 0 END) AS OtherCount
FROM dbo.LoginHistory
WHERE LoginDate >= DATEADD(DAY, -13, SYSUTCDATETIME())
GROUP BY CONVERT(date, LoginDate)
ORDER BY DayUtc;", conn))
                    using (var r = dayCmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            byDay.Add(new
                            {
                                day = r.GetDateTime(0).ToString("yyyy-MM-dd"),
                                success = GetInt(r, 1),
                                failed = GetInt(r, 2),
                                other = GetInt(r, 3)
                            });
                        }
                    }

                    using (var userCmd = new SqlCommand(@"
SELECT TOP 8
    h.UserName,
    COUNT(*) AS Attempts,
    SUM(CASE WHEN h.LoginResult = N'Failed' THEN 1 ELSE 0 END) AS FailedCount
FROM dbo.LoginHistory h
GROUP BY h.UserName
ORDER BY COUNT(*) DESC;", conn))
                    using (var r = userCmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            topUsers.Add(new
                            {
                                userName = r.GetString(0),
                                attempts = GetInt(r, 1),
                                failed = GetInt(r, 2)
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.LoginHistory h
LEFT JOIN dbo.Users u ON u.UserId = h.UserId
WHERE (@status IS NULL OR @status = N'ALL' OR h.LoginResult = @status)
  AND (
        @q IS NULL OR @q = N''
        OR h.UserName LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(h.IpAddress, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(h.FailureReason, N'') LIKE N'%' + @q + N'%'
        OR h.LoginResult LIKE N'%' + @q + N'%'
      );

SELECT
    h.LoginHistoryId, h.UserId, h.UserName, h.LoginDate, h.IpAddress,
    h.UserAgent, h.LoginResult, h.FailureReason,
    u.DisplayName AS DisplayName
FROM dbo.LoginHistory h
LEFT JOIN dbo.Users u ON u.UserId = h.UserId
WHERE (@status IS NULL OR @status = N'ALL' OR h.LoginResult = @status)
  AND (
        @q IS NULL OR @q = N''
        OR h.UserName LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(h.IpAddress, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(h.FailureReason, N'') LIKE N'%' + @q + N'%'
        OR h.LoginResult LIKE N'%' + @q + N'%'
      )
ORDER BY h.LoginDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = Convert.ToInt64(reader.GetValue(0)),
                                    userId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    userName = reader.GetString(2),
                                    loginDate = reader.GetDateTime(3),
                                    ipAddress = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    userAgent = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    loginResult = reader.GetString(6),
                                    failureReason = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    displayName = reader.IsDBNull(8) ? null : reader.GetString(8)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            var byResult = new List<object>
            {
                new { name = "Success", count = success },
                new { name = "Failed", count = failed },
                new { name = "Locked", count = locked },
                new { name = "MfaRequired", count = mfaRequired }
            };

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalEvents = globalTotal > 0 ? globalTotal : total, success, failed, locked, mfaRequired },
                charts = new { byResult, byDay, topUsers },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("notifications")]
        [AllowAnonymous]
        public IHttpActionResult GetNotifications(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var unread = 0;
            var read = 0;
            var statusFilter = string.IsNullOrWhiteSpace(status) || string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : status.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN ReadDate IS NULL AND StatusCode <> N'Read' THEN 1 ELSE 0 END),
    SUM(CASE WHEN ReadDate IS NOT NULL OR StatusCode = N'Read' THEN 1 ELSE 0 END)
FROM dbo.Notifications;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            unread = GetInt(r, 1);
                            read = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Notifications n
LEFT JOIN dbo.Users u ON u.UserId = n.UserId
WHERE (
        @status IS NULL
        OR (@status = N'Unread' AND n.ReadDate IS NULL AND n.StatusCode <> N'Read')
        OR (@status = N'Read' AND (n.ReadDate IS NOT NULL OR n.StatusCode = N'Read'))
        OR (@status <> N'Unread' AND @status <> N'Read' AND n.StatusCode = @status)
      )
  AND (
        @q IS NULL OR @q = N''
        OR ISNULL(n.Subject, N'') LIKE N'%' + @q + N'%'
        OR n.Body LIKE N'%' + @q + N'%'
        OR n.ChannelCode LIKE N'%' + @q + N'%'
        OR ISNULL(n.EntityType, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(u.UserName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    n.NotificationId, n.UserId, u.UserName, u.DisplayName,
    n.ChannelCode, n.Subject, n.Body, n.StatusCode,
    n.SentDate, n.ReadDate, n.EntityType, n.EntityId, n.CreatedDate,
    CASE WHEN n.ReadDate IS NULL AND n.StatusCode <> N'Read' THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS IsRead
FROM dbo.Notifications n
LEFT JOIN dbo.Users u ON u.UserId = n.UserId
WHERE (
        @status IS NULL
        OR (@status = N'Unread' AND n.ReadDate IS NULL AND n.StatusCode <> N'Read')
        OR (@status = N'Read' AND (n.ReadDate IS NOT NULL OR n.StatusCode = N'Read'))
        OR (@status <> N'Unread' AND @status <> N'Read' AND n.StatusCode = @status)
      )
  AND (
        @q IS NULL OR @q = N''
        OR ISNULL(n.Subject, N'') LIKE N'%' + @q + N'%'
        OR n.Body LIKE N'%' + @q + N'%'
        OR n.ChannelCode LIKE N'%' + @q + N'%'
        OR ISNULL(n.EntityType, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(u.UserName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY
    CASE WHEN n.ReadDate IS NULL AND n.StatusCode <> N'Read' THEN 0 ELSE 1 END,
    n.CreatedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, statusFilter, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                var body = reader.GetString(6);
                                items.Add(new
                                {
                                    id = Convert.ToInt64(reader.GetValue(0)),
                                    userId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    userName = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    displayName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    channel = reader.GetString(4),
                                    subject = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    body,
                                    preview = body.Length > 120 ? body.Substring(0, 117) + "..." : body,
                                    status = reader.GetString(7),
                                    sentDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                                    readDate = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9),
                                    entityType = reader.IsDBNull(10) ? null : reader.GetString(10),
                                    entityId = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11),
                                    createdDate = reader.GetDateTime(12),
                                    isRead = !reader.IsDBNull(13) && reader.GetBoolean(13)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalNotifications = total, unread, read },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("notifications/read-all")]
        [AllowAnonymous]
        public IHttpActionResult MarkAllNotificationsRead()
        {
            var updated = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.Notifications
SET ReadDate = ISNULL(ReadDate, SYSUTCDATETIME()),
    StatusCode = N'Read'
WHERE ReadDate IS NULL OR StatusCode <> N'Read';", conn))
                {
                    updated = cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                return Ok(new { updated = 0, at = DateTime.UtcNow, source = "demo" });
            }

            return Ok(new { updated, at = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("notifications/{id:long}/read")]
        [AllowAnonymous]
        public IHttpActionResult MarkNotificationRead(long id)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.Notifications
SET ReadDate = ISNULL(ReadDate, SYSUTCDATETIME()),
    StatusCode = N'Read'
WHERE NotificationId = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    var rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        return NotFound();
                    }
                }
            }
            catch
            {
                return Ok(new { id, isRead = true, readAt = DateTime.UtcNow, source = "demo" });
            }

            return Ok(new { id, isRead = true, readAt = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("notification-templates")]
        [AllowAnonymous]
        public IHttpActionResult GetNotificationTemplates(
            [FromUri] string q = null,
            [FromUri] string channel = null,
            [FromUri] string active = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var activeCount = 0;
            var emailCount = 0;
            var channelFilter = string.IsNullOrWhiteSpace(channel) || string.Equals(channel, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : channel.Trim();
            bool? activeFilter = null;
            if (!string.IsNullOrWhiteSpace(active) && !string.Equals(active, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(active, "1", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "true", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "active", StringComparison.OrdinalIgnoreCase))
                    activeFilter = true;
                else if (string.Equals(active, "0", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "false", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(active, "inactive", StringComparison.OrdinalIgnoreCase))
                    activeFilter = false;
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END),
    SUM(CASE WHEN ChannelCode = N'Email' THEN 1 ELSE 0 END)
FROM dbo.NotificationTemplates;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            activeCount = GetInt(r, 1);
                            emailCount = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.NotificationTemplates t
WHERE (@channel IS NULL OR t.ChannelCode = @channel)
  AND (@active IS NULL OR t.IsActive = @active)
  AND (
        @q IS NULL OR @q = N''
        OR t.TemplateCode LIKE N'%' + @q + N'%'
        OR t.TemplateName LIKE N'%' + @q + N'%'
        OR ISNULL(t.Subject, N'') LIKE N'%' + @q + N'%'
        OR t.BodyTemplate LIKE N'%' + @q + N'%'
      );

SELECT
    t.TemplateId, t.TemplateCode, t.TemplateName, t.ChannelCode,
    t.Subject, t.BodyTemplate, t.IsActive, t.CreatedDate
FROM dbo.NotificationTemplates t
WHERE (@channel IS NULL OR t.ChannelCode = @channel)
  AND (@active IS NULL OR t.IsActive = @active)
  AND (
        @q IS NULL OR @q = N''
        OR t.TemplateCode LIKE N'%' + @q + N'%'
        OR t.TemplateName LIKE N'%' + @q + N'%'
        OR ISNULL(t.Subject, N'') LIKE N'%' + @q + N'%'
        OR t.BodyTemplate LIKE N'%' + @q + N'%'
      )
ORDER BY t.ChannelCode, t.TemplateName
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@channel", (object)channelFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@active", activeFilter.HasValue ? (object)activeFilter.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                var body = reader.GetString(5);
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    code = reader.GetString(1),
                                    name = reader.GetString(2),
                                    channel = reader.GetString(3),
                                    subject = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    body,
                                    bodyPreview = body.Length <= 120 ? body : body.Substring(0, 117) + "...",
                                    isActive = !reader.IsDBNull(6) && reader.GetBoolean(6),
                                    createdDate = reader.GetDateTime(7)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalTemplates = total, active = activeCount, email = emailCount },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("notification-templates")]
        [AllowAnonymous]
        public IHttpActionResult CreateNotificationTemplate([FromBody] NotificationTemplateRequest request)
        {
            request = request ?? new NotificationTemplateRequest();
            var code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
            var name = (request.Name ?? string.Empty).Trim();
            var channel = string.IsNullOrWhiteSpace(request.Channel) ? "Email" : request.Channel.Trim();
            var subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim();
            var body = (request.Body ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(code) || code.Length < 2)
                return BadRequest("Template code is required (min 2 characters).");
            if (string.IsNullOrEmpty(name))
                return BadRequest("Template name is required.");
            if (string.IsNullOrEmpty(body))
                return BadRequest("Body template is required.");

            var id = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
INSERT INTO dbo.NotificationTemplates (TemplateCode, TemplateName, ChannelCode, Subject, BodyTemplate, IsActive, CreatedDate)
VALUES (@code, @name, @channel, @subject, @body, @isActive, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                {
                    cmd.Parameters.AddWithValue("@code", code);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@channel", channel);
                    cmd.Parameters.AddWithValue("@subject", (object)subject ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@body", body);
                    cmd.Parameters.AddWithValue("@isActive", request.IsActive);
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new
            {
                id,
                code,
                name,
                channel,
                subject,
                body,
                isActive = request.IsActive
            });
        }

        [HttpPut]
        [Route("notification-templates/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult UpdateNotificationTemplate(int id, [FromBody] NotificationTemplateRequest request)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            request = request ?? new NotificationTemplateRequest();
            var name = (request.Name ?? string.Empty).Trim();
            var channel = string.IsNullOrWhiteSpace(request.Channel) ? "Email" : request.Channel.Trim();
            var subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim();
            var body = (request.Body ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(name))
                return BadRequest("Template name is required.");
            if (string.IsNullOrEmpty(body))
                return BadRequest("Body template is required.");

            var updated = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.NotificationTemplates
SET TemplateName = @name,
    ChannelCode = @channel,
    Subject = @subject,
    BodyTemplate = @body,
    IsActive = @isActive
WHERE TemplateId = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@channel", channel);
                    cmd.Parameters.AddWithValue("@subject", (object)subject ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@body", body);
                    cmd.Parameters.AddWithValue("@isActive", request.IsActive);
                    updated = cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            if (updated == 0) return NotFound();
            return Ok(new { id, name, channel, subject, body, isActive = request.IsActive, updated = true });
        }

        public class NotificationTemplateRequest
        {
            public string Code { get; set; }
            public string Name { get; set; }
            public string Channel { get; set; }
            public string Subject { get; set; }
            public string Body { get; set; }
            public bool IsActive { get; set; }
        }

        [HttpGet]
        [Route("admin/users")]
        [AllowAnonymous]
        public IHttpActionResult GetAdminUsers(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var active = 0;
            var inactive = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END),
    SUM(CASE WHEN IsActive = 0 THEN 1 ELSE 0 END)
FROM dbo.Users WHERE IsDeleted = 0;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            active = GetInt(r, 1);
                            inactive = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Users u
WHERE u.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL'
       OR (@status = N'Active' AND u.IsActive = 1)
       OR (@status = N'Inactive' AND u.IsActive = 0))
  AND (
        @q IS NULL OR @q = N''
        OR u.Email LIKE N'%' + @q + N'%'
        OR u.UserName LIKE N'%' + @q + N'%'
        OR u.FirstName LIKE N'%' + @q + N'%'
        OR u.LastName LIKE N'%' + @q + N'%'
        OR ISNULL(u.DepartmentCode, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    u.UserId, u.Email, u.UserName, u.FirstName, u.LastName, u.DisplayName,
    u.DepartmentCode, u.IsActive, u.CreatedDate,
    STUFF((
        SELECT N', ' + r.RoleName
        FROM dbo.UserRoles ur
        INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = u.UserId
        FOR XML PATH(N''), TYPE).value(N'.', N'NVARCHAR(MAX)'), 1, 2, N'') AS Roles
FROM dbo.Users u
WHERE u.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL'
       OR (@status = N'Active' AND u.IsActive = 1)
       OR (@status = N'Inactive' AND u.IsActive = 0))
  AND (
        @q IS NULL OR @q = N''
        OR u.Email LIKE N'%' + @q + N'%'
        OR u.UserName LIKE N'%' + @q + N'%'
        OR u.FirstName LIKE N'%' + @q + N'%'
        OR u.LastName LIKE N'%' + @q + N'%'
        OR ISNULL(u.DepartmentCode, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY u.LastName, u.FirstName
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    email = reader.GetString(1),
                                    userName = reader.GetString(2),
                                    firstName = reader.GetString(3),
                                    lastName = reader.GetString(4),
                                    displayName = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    department = reader.IsDBNull(6) ? null : reader.GetString(6),
                                    status = reader.GetBoolean(7) ? "Active" : "Inactive",
                                    createdDate = reader.GetDateTime(8),
                                    roles = reader.IsDBNull(9) ? null : reader.GetString(9)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalUsers = total, active, inactive },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("admin/users/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetAdminUser(int id)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            try
            {
                using (var conn = OpenConnection())
                {
                    object user = null;
                    using (var cmd = new SqlCommand(@"
SELECT
    u.UserId, u.Email, u.UserName, u.FirstName, u.LastName, u.DisplayName,
    u.PhoneNumber, u.DepartmentCode, u.EmployeeId,
    u.IsActive, u.IsLocked, u.FailedLoginCount, u.LastLoginDate,
    u.MustChangePassword, u.PasswordChangedDate, u.CreatedDate, u.ModifiedDate
FROM dbo.Users u
WHERE u.UserId = @id AND u.IsDeleted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read()) return NotFound();
                            user = new
                            {
                                id = reader.GetInt32(0),
                                email = reader.GetString(1),
                                userName = reader.GetString(2),
                                firstName = reader.GetString(3),
                                lastName = reader.GetString(4),
                                displayName = reader.IsDBNull(5) ? null : reader.GetString(5),
                                phoneNumber = reader.IsDBNull(6) ? null : reader.GetString(6),
                                department = reader.IsDBNull(7) ? null : reader.GetString(7),
                                employeeId = reader.IsDBNull(8) ? null : reader.GetString(8),
                                isActive = !reader.IsDBNull(9) && reader.GetBoolean(9),
                                status = (!reader.IsDBNull(9) && reader.GetBoolean(9)) ? "Active" : "Inactive",
                                isLocked = !reader.IsDBNull(10) && reader.GetBoolean(10),
                                failedLoginCount = reader.IsDBNull(11) ? 0 : reader.GetInt32(11),
                                lastLoginDate = reader.IsDBNull(12) ? (DateTime?)null : reader.GetDateTime(12),
                                mustChangePassword = !reader.IsDBNull(13) && reader.GetBoolean(13),
                                passwordChangedDate = reader.IsDBNull(14) ? (DateTime?)null : reader.GetDateTime(14),
                                createdDate = reader.GetDateTime(15),
                                modifiedDate = reader.IsDBNull(16) ? (DateTime?)null : reader.GetDateTime(16)
                            };
                        }
                    }

                    var roles = new List<object>();
                    var roleIds = new List<int>();
                    using (var cmd = new SqlCommand(@"
SELECT r.RoleId, r.RoleCode, r.RoleName, r.Description, ur.AssignedDate
FROM dbo.UserRoles ur
INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
WHERE ur.UserId = @id
ORDER BY r.RoleName;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var roleId = reader.GetInt32(0);
                                roleIds.Add(roleId);
                                roles.Add(new
                                {
                                    id = roleId,
                                    roleCode = reader.GetString(1),
                                    roleName = reader.GetString(2),
                                    description = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    assignedDate = reader.GetDateTime(4)
                                });
                            }
                        }
                    }

                    var allRoles = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT RoleId, RoleCode, RoleName, Description, IsActive
FROM dbo.Roles
WHERE IsActive = 1
ORDER BY RoleName;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var rid = reader.GetInt32(0);
                            allRoles.Add(new
                            {
                                id = rid,
                                roleCode = reader.GetString(1),
                                roleName = reader.GetString(2),
                                description = reader.IsDBNull(3) ? null : reader.GetString(3),
                                assigned = roleIds.Contains(rid)
                            });
                        }
                    }

                    return Ok(new
                    {
                        user,
                        roles,
                        roleIds,
                        allRoles,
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
        [Route("admin/users")]
        [AllowAnonymous]
        public IHttpActionResult CreateAdminUser([FromBody] AdminUserRequest request)
        {
            request = request ?? new AdminUserRequest();
            var email = (request.Email ?? string.Empty).Trim();
            var userName = (request.UserName ?? string.Empty).Trim();
            var firstName = (request.FirstName ?? string.Empty).Trim();
            var lastName = (request.LastName ?? string.Empty).Trim();
            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            var dept = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim();
            var employeeId = string.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId.Trim();
            var password = string.IsNullOrWhiteSpace(request.Password)
                ? "$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION"
                : request.Password.Trim();

            if (string.IsNullOrEmpty(email) || email.IndexOf('@') < 0)
                return BadRequest("A valid email is required.");
            if (string.IsNullOrEmpty(userName))
                userName = email;
            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
                return BadRequest("First name and last name are required.");
            if (password.Length < 8)
                return BadRequest("Password must be at least 8 characters.");

            var id = 0;
            try
            {
                using (var conn = OpenConnection())
                {
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Users
    (Email, UserName, PasswordHash, Salt, FirstName, LastName, PhoneNumber, DepartmentCode, EmployeeId,
     IsActive, IsLocked, FailedLoginCount, MustChangePassword, IsDeleted, CreatedDate, PasswordChangedDate)
VALUES
    (@email, @userName, @passwordHash, @salt, @firstName, @lastName, @phone, @dept, @employeeId,
     @isActive, 0, 0, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@userName", userName);
                        cmd.Parameters.AddWithValue("@passwordHash", password);
                        cmd.Parameters.AddWithValue("@salt", "apex_salt_placeholder");
                        cmd.Parameters.AddWithValue("@firstName", firstName);
                        cmd.Parameters.AddWithValue("@lastName", lastName);
                        cmd.Parameters.AddWithValue("@phone", (object)phone ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@dept", (object)dept ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@employeeId", (object)employeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@isActive", request.IsActive ?? true);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    AssignUserRoles(conn, id, request.RoleIds);
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new { id, email, userName, firstName, lastName, isActive = request.IsActive ?? true });
        }

        [HttpPut]
        [Route("admin/users/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult UpdateAdminUser(int id, [FromBody] AdminUserRequest request)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            request = request ?? new AdminUserRequest();
            var firstName = (request.FirstName ?? string.Empty).Trim();
            var lastName = (request.LastName ?? string.Empty).Trim();
            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            var dept = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim();
            var employeeId = string.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId.Trim();
            var isActive = request.IsActive ?? true;

            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
                return BadRequest("First name and last name are required.");

            var updated = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.Users
SET FirstName = @firstName,
    LastName = @lastName,
    PhoneNumber = @phone,
    DepartmentCode = @dept,
    EmployeeId = @employeeId,
    IsActive = @isActive,
    IsLocked = @isLocked,
    MustChangePassword = @mustChange,
    ModifiedDate = SYSUTCDATETIME()
WHERE UserId = @id AND IsDeleted = 0;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@firstName", firstName);
                    cmd.Parameters.AddWithValue("@lastName", lastName);
                    cmd.Parameters.AddWithValue("@phone", (object)phone ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@dept", (object)dept ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@employeeId", (object)employeeId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@isActive", isActive);
                    cmd.Parameters.AddWithValue("@isLocked", request.IsLocked);
                    cmd.Parameters.AddWithValue("@mustChange", request.MustChangePassword);
                    updated = cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            if (updated == 0) return NotFound();
            return Ok(new
            {
                id,
                firstName,
                lastName,
                isActive,
                status = isActive ? "Active" : "Inactive",
                updated = true
            });
        }

        [HttpPut]
        [Route("admin/users/{id:int}/status")]
        [AllowAnonymous]
        public IHttpActionResult SetAdminUserStatus(int id, [FromBody] AdminUserStatusRequest request)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            request = request ?? new AdminUserStatusRequest();
            var updated = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.Users
SET IsActive = @isActive, ModifiedDate = SYSUTCDATETIME()
WHERE UserId = @id AND IsDeleted = 0;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@isActive", request.IsActive);
                    updated = cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            if (updated == 0) return NotFound();
            return Ok(new
            {
                id,
                isActive = request.IsActive,
                status = request.IsActive ? "Active" : "Inactive"
            });
        }

        [HttpPut]
        [Route("admin/users/{id:int}/roles")]
        [AllowAnonymous]
        public IHttpActionResult SetAdminUserRoles(int id, [FromBody] AdminUserRolesRequest request)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            request = request ?? new AdminUserRolesRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    using (var existsCmd = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Users WHERE UserId = @id AND IsDeleted = 0;", conn))
                    {
                        existsCmd.Parameters.AddWithValue("@id", id);
                        if (Convert.ToInt32(existsCmd.ExecuteScalar()) <= 0) return NotFound();
                    }
                    AssignUserRoles(conn, id, request.RoleIds);
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new { id, roleIds = request.RoleIds ?? new int[0], updated = true });
        }

        private static void AssignUserRoles(SqlConnection conn, int userId, int[] roleIds)
        {
            using (var clear = new SqlCommand("DELETE FROM dbo.UserRoles WHERE UserId = @userId;", conn))
            {
                clear.Parameters.AddWithValue("@userId", userId);
                clear.ExecuteNonQuery();
            }

            if (roleIds == null || roleIds.Length == 0) return;

            foreach (var roleId in roleIds.Distinct())
            {
                if (roleId <= 0) continue;
                using (var ins = new SqlCommand(@"
INSERT INTO dbo.UserRoles (UserId, RoleId, AssignedDate)
VALUES (@userId, @roleId, SYSUTCDATETIME());", conn))
                {
                    ins.Parameters.AddWithValue("@userId", userId);
                    ins.Parameters.AddWithValue("@roleId", roleId);
                    try { ins.ExecuteNonQuery(); }
                    catch { /* skip invalid role ids */ }
                }
            }
        }

        public class AdminUserRequest
        {
            public string Email { get; set; }
            public string UserName { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string PhoneNumber { get; set; }
            public string Department { get; set; }
            public string EmployeeId { get; set; }
            public string Password { get; set; }
            public bool? IsActive { get; set; }
            public bool IsLocked { get; set; }
            public bool MustChangePassword { get; set; }
            public int[] RoleIds { get; set; }
        }

        public class AdminUserStatusRequest
        {
            public bool IsActive { get; set; }
        }

        public class AdminUserRolesRequest
        {
            public int[] RoleIds { get; set; }
        }

        [HttpGet]
        [Route("admin/roles")]
        [AllowAnonymous]
        public IHttpActionResult GetAdminRoles()
        {
            var items = new List<object>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT r.RoleId, r.RoleCode, r.RoleName, r.Description, r.IsActive,
       (SELECT COUNT(*) FROM dbo.UserRoles ur WHERE ur.RoleId = r.RoleId) AS UserCount
FROM dbo.Roles r
ORDER BY r.RoleName;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new
                        {
                            id = reader.GetInt32(0),
                            roleCode = reader.GetString(1),
                            roleName = reader.GetString(2),
                            description = reader.IsDBNull(3) ? null : reader.GetString(3),
                            status = (!reader.IsDBNull(4) && reader.GetBoolean(4)) ? "Active" : "Inactive",
                            userCount = Convert.ToInt32(reader.GetValue(5))
                        });
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                total = items.Count,
                stats = new { totalRoles = items.Count },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("admin/permissions")]
        [AllowAnonymous]
        public IHttpActionResult GetAdminPermissions([FromUri] string q = null, [FromUri] string module = null)
        {
            var roles = new List<object>();
            var permissions = new List<object>();
            var grants = new List<object>();
            var modules = new List<object>();
            var roleCount = 0;
            var permissionCount = 0;
            var grantCount = 0;
            var moduleFilter = string.IsNullOrWhiteSpace(module) || string.Equals(module, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : module.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var cmd = new SqlCommand(@"
SELECT r.RoleId, r.RoleCode, r.RoleName, r.IsActive,
       (SELECT COUNT(*) FROM dbo.RolePermissions rp WHERE rp.RoleId = r.RoleId) AS GrantCount
FROM dbo.Roles r
WHERE r.IsActive = 1
ORDER BY
    CASE r.RoleCode
        WHEN N'ADMIN' THEN 0
        WHEN N'UNDERWRITER' THEN 1
        WHEN N'ADJUSTER' THEN 2
        WHEN N'BILLING' THEN 3
        WHEN N'CSR' THEN 4
        WHEN N'BROKER_USER' THEN 5
        ELSE 9
    END,
    r.RoleName;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            roleCount++;
                            roles.Add(new
                            {
                                id = reader.GetInt32(0),
                                code = reader.GetString(1),
                                name = reader.GetString(2),
                                isActive = !reader.IsDBNull(3) && reader.GetBoolean(3),
                                grantCount = Convert.ToInt32(reader.GetValue(4))
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT p.PermissionId, p.PermissionCode, p.PermissionName, p.ModuleCode, p.Description
FROM dbo.Permissions p
WHERE (@module IS NULL OR p.ModuleCode = @module)
  AND (
        @q IS NULL OR @q = N''
        OR p.PermissionCode LIKE N'%' + @q + N'%'
        OR p.PermissionName LIKE N'%' + @q + N'%'
        OR ISNULL(p.ModuleCode, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(p.Description, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY p.ModuleCode, p.PermissionCode;", conn))
                    {
                        cmd.Parameters.AddWithValue("@module", (object)moduleFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                permissionCount++;
                                permissions.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    code = reader.GetString(1),
                                    name = reader.GetString(2),
                                    moduleCode = reader.IsDBNull(3) ? "Other" : reader.GetString(3),
                                    description = reader.IsDBNull(4) ? null : reader.GetString(4)
                                });
                            }
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT r.RoleCode, p.PermissionCode
FROM dbo.RolePermissions rp
INNER JOIN dbo.Roles r ON r.RoleId = rp.RoleId
INNER JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
WHERE r.IsActive = 1
  AND (@module IS NULL OR p.ModuleCode = @module)
  AND (
        @q IS NULL OR @q = N''
        OR p.PermissionCode LIKE N'%' + @q + N'%'
        OR p.PermissionName LIKE N'%' + @q + N'%'
        OR ISNULL(p.ModuleCode, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY r.RoleCode, p.PermissionCode;", conn))
                    {
                        cmd.Parameters.AddWithValue("@module", (object)moduleFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                grantCount++;
                                grants.Add(new
                                {
                                    roleCode = reader.GetString(0),
                                    permissionCode = reader.GetString(1)
                                });
                            }
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT ISNULL(ModuleCode, N'Other') AS ModuleCode, COUNT(*) AS PermissionCount
FROM dbo.Permissions
GROUP BY ISNULL(ModuleCode, N'Other')
ORDER BY ModuleCode;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            modules.Add(new
                            {
                                code = reader.GetString(0),
                                permissionCount = Convert.ToInt32(reader.GetValue(1))
                            });
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                roles,
                permissions,
                grants,
                modules,
                stats = new
                {
                    roleCount,
                    permissionCount,
                    grantCount,
                    moduleCount = modules.Count
                },
                readOnly = true,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("admin/featureFlags")]
        [AllowAnonymous]
        public IHttpActionResult GetFeatureFlags()
        {
            var items = new List<object>();
            var enabledCount = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT FeatureFlagId, FlagKey, FlagName, IsEnabled, Description, RolloutPercentage, ModifiedDate, CreatedDate
FROM app.FeatureFlags
ORDER BY FlagKey;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var enabled = reader.GetBoolean(3);
                        if (enabled) enabledCount++;
                        items.Add(new
                        {
                            id = reader.GetInt32(0),
                            flagKey = reader.GetString(1),
                            flagName = reader.GetString(2),
                            isEnabled = enabled,
                            status = enabled ? "Enabled" : "Disabled",
                            description = reader.IsDBNull(4) ? null : reader.GetString(4),
                            rolloutPercentage = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5),
                            modifiedDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                            createdDate = reader.GetDateTime(7)
                        });
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                total = items.Count,
                stats = new
                {
                    totalFlags = items.Count,
                    enabled = enabledCount
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("admin/systemSettings")]
        [AllowAnonymous]
        public IHttpActionResult GetSystemSettings(
            [FromUri] string q = null,
            [FromUri] string category = null)
        {
            var items = new List<object>();
            var categories = new List<object>();
            var total = 0;
            var editable = 0;
            var encrypted = 0;
            var categoryFilter = string.IsNullOrWhiteSpace(category) || string.Equals(category, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : category.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN IsEncrypted = 0 THEN 1 ELSE 0 END),
    SUM(CASE WHEN IsEncrypted = 1 THEN 1 ELSE 0 END)
FROM app.SystemSettings;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            editable = GetInt(r, 1);
                            encrypted = GetInt(r, 2);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT ISNULL(CategoryCode, N'General') AS CategoryCode, COUNT(*) AS SettingCount
FROM app.SystemSettings
GROUP BY ISNULL(CategoryCode, N'General')
ORDER BY CategoryCode;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            categories.Add(new
                            {
                                code = reader.GetString(0),
                                count = Convert.ToInt32(reader.GetValue(1))
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT
    SettingId, SettingKey, SettingValue, DataTypeCode,
    ISNULL(CategoryCode, N'General') AS CategoryCode,
    Description, IsEncrypted, ModifiedBy, ModifiedDate, CreatedDate
FROM app.SystemSettings
WHERE (@category IS NULL OR ISNULL(CategoryCode, N'General') = @category)
  AND (
        @q IS NULL OR @q = N''
        OR SettingKey LIKE N'%' + @q + N'%'
        OR SettingValue LIKE N'%' + @q + N'%'
        OR ISNULL(CategoryCode, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(Description, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY ISNULL(CategoryCode, N'General'), SettingKey;", conn))
                    {
                        cmd.Parameters.AddWithValue("@category", (object)categoryFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var isEncrypted = !reader.IsDBNull(6) && reader.GetBoolean(6);
                                var rawValue = reader.GetString(2);
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    key = reader.GetString(1),
                                    value = isEncrypted ? "••••••••" : rawValue,
                                    dataType = reader.GetString(3),
                                    category = reader.GetString(4),
                                    description = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    isEncrypted,
                                    canEdit = !isEncrypted,
                                    modifiedBy = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                    modifiedDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                                    createdDate = reader.GetDateTime(9)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                categories,
                total = items.Count,
                stats = new { totalSettings = total, editable, encrypted },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPut]
        [Route("admin/systemSettings/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult UpdateSystemSetting(int id, [FromBody] SystemSettingUpdateRequest request)
        {
            request = request ?? new SystemSettingUpdateRequest();
            if (id <= 0) return BadRequest("Invalid setting id.");
            if (request.Value == null) return BadRequest("Value is required.");

            var value = request.Value.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    string dataType = null;
                    var isEncrypted = false;
                    using (var load = new SqlCommand(@"
SELECT DataTypeCode, IsEncrypted
FROM app.SystemSettings
WHERE SettingId = @id;", conn))
                    {
                        load.Parameters.AddWithValue("@id", id);
                        using (var reader = load.ExecuteReader())
                        {
                            if (!reader.Read()) return NotFound();
                            dataType = reader.GetString(0);
                            isEncrypted = !reader.IsDBNull(1) && reader.GetBoolean(1);
                        }
                    }

                    if (isEncrypted)
                    {
                        return Content(System.Net.HttpStatusCode.BadRequest, new { error = "Encrypted settings cannot be edited from this screen." });
                    }

                    if (string.Equals(dataType, "Int", StringComparison.OrdinalIgnoreCase))
                    {
                        int parsed;
                        if (!int.TryParse(value, out parsed))
                        {
                            return BadRequest("Value must be an integer.");
                        }
                        value = parsed.ToString();
                    }
                    else if (string.Equals(dataType, "Bool", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(dataType, "Boolean", StringComparison.OrdinalIgnoreCase))
                    {
                        var normalized = value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1" || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                            ? "true"
                            : (value.Equals("false", StringComparison.OrdinalIgnoreCase) || value == "0" || value.Equals("no", StringComparison.OrdinalIgnoreCase) ? "false" : null);
                        if (normalized == null) return BadRequest("Value must be true or false.");
                        value = normalized;
                    }

                    using (var cmd = new SqlCommand(@"
UPDATE app.SystemSettings
SET SettingValue = @value,
    ModifiedBy = 1,
    ModifiedDate = SYSUTCDATETIME()
WHERE SettingId = @id AND IsEncrypted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@value", value);
                        var rows = cmd.ExecuteNonQuery();
                        if (rows == 0) return NotFound();
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new { id, value, updated = true, modifiedDate = DateTime.UtcNow });
        }

        public class SystemSettingUpdateRequest
        {
            public string Value { get; set; }
        }

        [HttpGet]
        [Route("documents")]
        [AllowAnonymous]
        public IHttpActionResult GetDocuments(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] string type = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var active = 0;
            var archived = 0;
            var totalBytes = 0L;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT
    COUNT(*),
    SUM(CASE WHEN StatusCode IN (N'Active', N'Available', N'Indexed') THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode IN (N'Archived', N'Deleted', N'Retained') THEN 1 ELSE 0 END),
    ISNULL(SUM(FileSizeBytes), 0)
FROM dbo.Documents
WHERE IsDeleted = 0;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            active = GetInt(r, 1);
                            archived = GetInt(r, 2);
                            totalBytes = r.IsDBNull(3) ? 0L : Convert.ToInt64(r.GetValue(3));
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Documents d
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE d.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR d.StatusCode = @status)
  AND (@type IS NULL OR @type = N'ALL' OR d.DocumentTypeCode = @type)
  AND (
        @q IS NULL OR @q = N''
        OR d.Title LIKE N'%' + @q + N'%'
        OR d.FileName LIKE N'%' + @q + N'%'
        OR d.DocumentTypeCode LIKE N'%' + @q + N'%'
        OR d.MimeType LIKE N'%' + @q + N'%'
      );

SELECT
    d.DocumentId, d.DocumentTypeCode, d.Title, d.FileName, d.MimeType,
    d.FileSizeBytes, d.StatusCode, d.CreatedDate, d.ModifiedDate,
    u.DisplayName AS CreatedByName
FROM dbo.Documents d
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE d.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR d.StatusCode = @status)
  AND (@type IS NULL OR @type = N'ALL' OR d.DocumentTypeCode = @type)
  AND (
        @q IS NULL OR @q = N''
        OR d.Title LIKE N'%' + @q + N'%'
        OR d.FileName LIKE N'%' + @q + N'%'
        OR d.DocumentTypeCode LIKE N'%' + @q + N'%'
        OR d.MimeType LIKE N'%' + @q + N'%'
      )
ORDER BY d.CreatedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        BindSearch(cmd, q, status, page, pageSize);
                        cmd.Parameters.AddWithValue("@type",
                            string.IsNullOrWhiteSpace(type) || string.Equals(type, "ALL", StringComparison.OrdinalIgnoreCase)
                                ? (object)DBNull.Value
                                : type.Trim());
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    documentType = reader.GetString(1),
                                    title = reader.GetString(2),
                                    fileName = reader.GetString(3),
                                    mimeType = reader.GetString(4),
                                    fileSizeBytes = Convert.ToInt64(reader.GetValue(5)),
                                    status = reader.GetString(6),
                                    createdDate = reader.GetDateTime(7),
                                    modifiedDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                                    createdBy = reader.IsDBNull(9) ? null : reader.GetString(9)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty for UI error/demo handling
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new
                {
                    totalDocuments = total,
                    active,
                    archived,
                    totalSizeMb = Math.Round(totalBytes / (1024.0 * 1024.0), 1)
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("saved-searches")]
        [AllowAnonymous]
        public IHttpActionResult GetSavedSearches(
            [FromUri] string q = null,
            [FromUri] string type = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            NormalizePaging(ref page, ref pageSize);
            var items = new List<object>();
            var total = 0;
            var defaults = 0;
            var typeFilter = string.IsNullOrWhiteSpace(type) || string.Equals(type, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : type.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var stats = new SqlCommand(@"
SELECT COUNT(*), SUM(CASE WHEN IsDefault = 1 THEN 1 ELSE 0 END)
FROM app.SavedSearches;", conn))
                    using (var r = stats.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            total = GetInt(r, 0);
                            defaults = GetInt(r, 1);
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM app.SavedSearches s
LEFT JOIN dbo.Users u ON u.UserId = s.UserId
WHERE (@type IS NULL OR s.EntityType = @type)
  AND (
        @q IS NULL OR @q = N''
        OR s.SearchName LIKE N'%' + @q + N'%'
        OR s.SearchCriteria LIKE N'%' + @q + N'%'
        OR s.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    s.SavedSearchId, s.UserId, u.DisplayName, u.UserName,
    s.SearchName, s.EntityType, s.SearchCriteria, s.IsDefault, s.CreatedDate
FROM app.SavedSearches s
LEFT JOIN dbo.Users u ON u.UserId = s.UserId
WHERE (@type IS NULL OR s.EntityType = @type)
  AND (
        @q IS NULL OR @q = N''
        OR s.SearchName LIKE N'%' + @q + N'%'
        OR s.SearchCriteria LIKE N'%' + @q + N'%'
        OR s.EntityType LIKE N'%' + @q + N'%'
        OR ISNULL(u.DisplayName, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY s.IsDefault DESC, s.CreatedDate DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@type", (object)typeFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) total = GetInt(reader, 0);
                            reader.NextResult();
                            while (reader.Read())
                            {
                                var criteria = reader.GetString(6);
                                string queryText;
                                string criteriaType;
                                ParseSavedCriteria(criteria, reader.GetString(5), out queryText, out criteriaType);
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    userId = reader.GetInt32(1),
                                    displayName = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    userName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    name = reader.GetString(4),
                                    entityType = reader.GetString(5),
                                    searchCriteria = criteria,
                                    query = queryText,
                                    type = criteriaType,
                                    isDefault = !reader.IsDBNull(7) && reader.GetBoolean(7),
                                    createdDate = reader.GetDateTime(8)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new { totalSaved = total, defaults },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("saved-searches")]
        [AllowAnonymous]
        public IHttpActionResult CreateSavedSearch([FromBody] SavedSearchRequest request)
        {
            request = request ?? new SavedSearchRequest();
            var name = (request.Name ?? string.Empty).Trim();
            var query = (request.Query ?? string.Empty).Trim();
            var entityType = string.IsNullOrWhiteSpace(request.EntityType) ? "ALL" : request.EntityType.Trim();
            if (string.IsNullOrEmpty(name))
            {
                return BadRequest("Name is required.");
            }
            if (query.Length < 2)
            {
                return BadRequest("Query must be at least 2 characters.");
            }

            var criteria = "{\"q\":\"" + EscapeJson(query) + "\",\"type\":\"" + EscapeJson(entityType) + "\"}";
            var id = 0;
            try
            {
                using (var conn = OpenConnection())
                {
                    var userId = request.UserId.GetValueOrDefault();
                    if (userId <= 0)
                    {
                        userId = ScalarInt(conn, "SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId");
                        if (userId <= 0) userId = 1;
                    }

                    if (request.IsDefault)
                    {
                        using (var clear = new SqlCommand(
                            "UPDATE app.SavedSearches SET IsDefault = 0 WHERE UserId = @userId AND IsDefault = 1;", conn))
                        {
                            clear.Parameters.AddWithValue("@userId", userId);
                            clear.ExecuteNonQuery();
                        }
                    }

                    using (var cmd = new SqlCommand(@"
INSERT INTO app.SavedSearches (UserId, SearchName, EntityType, SearchCriteria, IsDefault, CreatedDate)
VALUES (@userId, @name, @entityType, @criteria, @isDefault, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@entityType", entityType);
                        cmd.Parameters.AddWithValue("@criteria", criteria);
                        cmd.Parameters.AddWithValue("@isDefault", request.IsDefault);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            return Ok(new
            {
                id,
                name,
                entityType,
                query,
                type = entityType,
                isDefault = request.IsDefault,
                searchCriteria = criteria
            });
        }

        [HttpDelete]
        [Route("saved-searches/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult DeleteSavedSearch(int id)
        {
            if (id <= 0) return BadRequest("Invalid id.");
            var deleted = 0;
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand("DELETE FROM app.SavedSearches WHERE SavedSearchId = @id;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    deleted = cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                return Ok(new { id, deleted = false, source = "demo" });
            }

            if (deleted == 0) return NotFound();
            return Ok(new { id, deleted = true });
        }

        public class SavedSearchRequest
        {
            public string Name { get; set; }
            public string Query { get; set; }
            public string EntityType { get; set; }
            public bool IsDefault { get; set; }
            public int? UserId { get; set; }
        }

        [HttpGet]
        [Route("search")]
        [AllowAnonymous]
        public IHttpActionResult GetGlobalSearch(
            [FromUri] string q = null,
            [FromUri] string type = null,
            [FromUri] int limit = 50)
        {
            if (limit <= 0 || limit > 100) limit = 50;
            var term = (q ?? string.Empty).Trim();
            var typeFilter = string.IsNullOrWhiteSpace(type) || string.Equals(type, "ALL", StringComparison.OrdinalIgnoreCase)
                ? null
                : type.Trim();
            var items = new List<object>();
            var customers = 0;
            var policies = 0;
            var claims = 0;
            var submissions = 0;
            var documents = 0;
            var perType = Math.Max(5, Math.Min(25, limit));

            if (term.Length < 2)
            {
                return Ok(new
                {
                    items,
                    q = term,
                    type = typeFilter ?? "ALL",
                    total = 0,
                    stats = new { customers, policies, claims, submissions, documents, minQueryLength = 2 },
                    message = "Enter at least 2 characters to search.",
                    generatedAtUtc = DateTime.UtcNow
                });
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var statsCmd = new SqlCommand(@"
SELECT
    (SELECT COUNT(*) FROM (
        SELECT TOP (@perType) c.CustomerId FROM dbo.Customers c
        WHERE c.IsDeleted = 0 AND (
            c.CustomerNumber LIKE N'%' + @q + N'%' OR c.LegalName LIKE N'%' + @q + N'%'
            OR ISNULL(c.DBAName, N'') LIKE N'%' + @q + N'%' OR ISNULL(c.TaxId, N'') LIKE N'%' + @q + N'%')
    ) c),
    (SELECT COUNT(*) FROM (
        SELECT TOP (@perType) p.PolicyId FROM dbo.Policies p
        LEFT JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
        WHERE p.IsDeleted = 0 AND (
            p.PolicyNumber LIKE N'%' + @q + N'%' OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%')
    ) p),
    (SELECT COUNT(*) FROM (
        SELECT TOP (@perType) cl.ClaimId FROM dbo.Claims cl
        LEFT JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
        LEFT JOIN dbo.Policies pol ON pol.PolicyId = cl.PolicyId
        WHERE cl.IsDeleted = 0 AND (
            cl.ClaimNumber LIKE N'%' + @q + N'%' OR ISNULL(cl.ClaimTypeCode, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%' OR ISNULL(pol.PolicyNumber, N'') LIKE N'%' + @q + N'%')
    ) cl),
    (SELECT COUNT(*) FROM (
        SELECT TOP (@perType) s.SubmissionId FROM dbo.Submissions s
        LEFT JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
        LEFT JOIN dbo.Products pr ON pr.ProductId = s.ProductId
        WHERE s.SubmissionNumber LIKE N'%' + @q + N'%'
           OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%'
           OR ISNULL(pr.ProductName, N'') LIKE N'%' + @q + N'%'
    ) s),
    (SELECT COUNT(*) FROM (
        SELECT TOP (@perType) d.DocumentId FROM dbo.Documents d
        WHERE d.IsDeleted = 0 AND (
            ISNULL(d.Title, N'') LIKE N'%' + @q + N'%' OR ISNULL(d.FileName, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(d.DocumentTypeCode, N'') LIKE N'%' + @q + N'%')
    ) d);", conn))
                    {
                        statsCmd.Parameters.AddWithValue("@q", term);
                        statsCmd.Parameters.AddWithValue("@perType", perType);
                        using (var r = statsCmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                customers = GetInt(r, 0);
                                policies = GetInt(r, 1);
                                claims = GetInt(r, 2);
                                submissions = GetInt(r, 3);
                                documents = GetInt(r, 4);
                            }
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT EntityType, EntityId, Reference, Title, Subtitle, StatusCode
FROM (
    SELECT TOP (@perType)
        N'Customer' AS EntityType,
        c.CustomerId AS EntityId,
        c.CustomerNumber AS Reference,
        c.LegalName AS Title,
        ISNULL(c.DBAName, N'') AS Subtitle,
        c.StatusCode AS StatusCode,
        1 AS SortGroup
    FROM dbo.Customers c
    WHERE c.IsDeleted = 0
      AND (
            c.CustomerNumber LIKE N'%' + @q + N'%'
            OR c.LegalName LIKE N'%' + @q + N'%'
            OR ISNULL(c.DBAName, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(c.TaxId, N'') LIKE N'%' + @q + N'%'
          )

    UNION ALL

    SELECT TOP (@perType)
        N'Policy',
        p.PolicyId,
        p.PolicyNumber,
        N'Policy ' + p.PolicyNumber,
        ISNULL(c.LegalName, N''),
        p.StatusCode,
        2
    FROM dbo.Policies p
    LEFT JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
    WHERE p.IsDeleted = 0
      AND (
            p.PolicyNumber LIKE N'%' + @q + N'%'
            OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%'
          )

    UNION ALL

    SELECT TOP (@perType)
        N'Claim',
        cl.ClaimId,
        cl.ClaimNumber,
        N'Claim ' + cl.ClaimNumber,
        ISNULL(c.LegalName, N'') + CASE WHEN pol.PolicyNumber IS NULL THEN N'' ELSE N' · ' + pol.PolicyNumber END,
        cl.ClaimStatusCode,
        3
    FROM dbo.Claims cl
    LEFT JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
    LEFT JOIN dbo.Policies pol ON pol.PolicyId = cl.PolicyId
    WHERE cl.IsDeleted = 0
      AND (
            cl.ClaimNumber LIKE N'%' + @q + N'%'
            OR ISNULL(cl.ClaimTypeCode, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(pol.PolicyNumber, N'') LIKE N'%' + @q + N'%'
          )

    UNION ALL

    SELECT TOP (@perType)
        N'Submission',
        s.SubmissionId,
        s.SubmissionNumber,
        N'Submission ' + s.SubmissionNumber,
        ISNULL(c.LegalName, N'') + CASE WHEN pr.ProductName IS NULL THEN N'' ELSE N' · ' + pr.ProductName END,
        s.StatusCode,
        4
    FROM dbo.Submissions s
    LEFT JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
    LEFT JOIN dbo.Products pr ON pr.ProductId = s.ProductId
    WHERE (
            s.SubmissionNumber LIKE N'%' + @q + N'%'
            OR ISNULL(c.LegalName, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(pr.ProductName, N'') LIKE N'%' + @q + N'%'
          )

    UNION ALL

    SELECT TOP (@perType)
        N'Document',
        d.DocumentId,
        ISNULL(d.FileName, CAST(d.DocumentId AS NVARCHAR(20))),
        ISNULL(d.Title, d.FileName),
        ISNULL(d.DocumentTypeCode, N'') + CASE WHEN d.MimeType IS NULL THEN N'' ELSE N' · ' + d.MimeType END,
        d.StatusCode,
        5
    FROM dbo.Documents d
    WHERE d.IsDeleted = 0
      AND (
            ISNULL(d.Title, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(d.FileName, N'') LIKE N'%' + @q + N'%'
            OR ISNULL(d.DocumentTypeCode, N'') LIKE N'%' + @q + N'%'
          )
) x
WHERE (@type IS NULL OR x.EntityType = @type)
ORDER BY x.SortGroup, x.Reference
OFFSET 0 ROWS FETCH NEXT @limit ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", term);
                        cmd.Parameters.AddWithValue("@type", (object)typeFilter ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@perType", perType);
                        cmd.Parameters.AddWithValue("@limit", limit);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var entityType = reader.GetString(0);
                                var entityId = reader.GetInt32(1);
                                string deepLinkState = null;
                                object deepLinkParams = null;
                                switch (entityType)
                                {
                                    case "Customer":
                                        deepLinkState = "app.workbench.record";
                                        deepLinkParams = new { type = "customer", id = entityId, tab = "overview" };
                                        break;
                                    case "Policy":
                                        deepLinkState = "app.workbench.record";
                                        deepLinkParams = new { type = "policy", id = entityId, tab = "overview" };
                                        break;
                                    case "Claim":
                                        deepLinkState = "app.workbench.record";
                                        deepLinkParams = new { type = "claim", id = entityId, tab = "overview" };
                                        break;
                                    case "Submission":
                                        deepLinkState = "app.workbench.record";
                                        deepLinkParams = new { type = "submission", id = entityId, tab = "overview" };
                                        break;
                                    case "Document":
                                        deepLinkState = "app.documents.viewer";
                                        deepLinkParams = new { documentId = entityId };
                                        break;
                                }

                                items.Add(new
                                {
                                    resultType = entityType,
                                    id = entityId,
                                    reference = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    title = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    subtitle = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    status = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    deepLinkState,
                                    deepLinkParams
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // leave empty
            }

            return Ok(new
            {
                items,
                q = term,
                type = typeFilter ?? "ALL",
                total = items.Count,
                stats = new { customers, policies, claims, submissions, documents, minQueryLength = 2 },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        private static void NormalizePaging(ref int page, ref int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 200) pageSize = 50;
        }

        /// <summary>
        /// When a policy is written for a Prospect, promote them to Active (does not clear Suspended).
        /// </summary>
        private static void PromoteProspectCustomerToActive(SqlConnection conn, int customerId)
        {
            if (customerId <= 0 || conn == null) return;
            using (var cmd = new SqlCommand(@"
UPDATE dbo.Customers
SET StatusCode = N'Active',
    ModifiedDate = SYSUTCDATETIME()
WHERE CustomerId = @id
  AND IsDeleted = 0
  AND StatusCode IN (N'Prospect', N'PROSPECT');", conn))
            {
                cmd.Parameters.AddWithValue("@id", customerId);
                cmd.ExecuteNonQuery();
            }
        }

        private static void BindSearch(SqlCommand cmd, string q, string status, int page, int pageSize)
        {
            cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(status) ? (object)DBNull.Value : status.Trim());
            cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
            cmd.Parameters.AddWithValue("@pageSize", pageSize);
        }

        private static int GetInt(SqlDataReader r, int i)
        {
            return r.IsDBNull(i) ? 0 : Convert.ToInt32(r.GetValue(i));
        }

        private static int ScalarInt(SqlConnection conn, string sql)
        {
            using (var cmd = new SqlCommand(sql, conn))
            {
                var val = cmd.ExecuteScalar();
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToInt32(val);
            }
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static void ParseSavedCriteria(string criteria, string entityTypeFallback, out string query, out string type)
        {
            query = criteria ?? string.Empty;
            type = string.IsNullOrWhiteSpace(entityTypeFallback) ? "ALL" : entityTypeFallback;
            if (string.IsNullOrWhiteSpace(criteria) || criteria[0] != '{')
            {
                return;
            }

            try
            {
                // Lightweight parse for {"q":"...","type":"..."} without pulling in JSON libs quirks
                var qIdx = criteria.IndexOf("\"q\"", StringComparison.OrdinalIgnoreCase);
                var tIdx = criteria.IndexOf("\"type\"", StringComparison.OrdinalIgnoreCase);
                if (qIdx >= 0)
                {
                    var extracted = ExtractJsonStringValue(criteria, qIdx);
                    if (!string.IsNullOrEmpty(extracted)) query = extracted;
                }
                if (tIdx >= 0)
                {
                    var extracted = ExtractJsonStringValue(criteria, tIdx);
                    if (!string.IsNullOrEmpty(extracted)) type = extracted;
                }
            }
            catch
            {
                // keep fallbacks
            }
        }

        private static string ExtractJsonStringValue(string json, int keyIndex)
        {
            var colon = json.IndexOf(':', keyIndex);
            if (colon < 0) return null;
            var startQuote = json.IndexOf('"', colon + 1);
            if (startQuote < 0) return null;
            var end = startQuote + 1;
            while (end < json.Length)
            {
                if (json[end] == '"' && json[end - 1] != '\\') break;
                end++;
            }
            if (end >= json.Length) return null;
            return json.Substring(startQuote + 1, end - startQuote - 1).Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static List<string> ParseWorkflowSteps(string definitionJson)
        {
            var steps = new List<string>();
            if (string.IsNullOrWhiteSpace(definitionJson)) return steps;

            try
            {
                var stepsIdx = definitionJson.IndexOf("\"steps\"", StringComparison.OrdinalIgnoreCase);
                if (stepsIdx < 0) return steps;
                var arrayStart = definitionJson.IndexOf('[', stepsIdx);
                var arrayEnd = definitionJson.IndexOf(']', arrayStart + 1);
                if (arrayStart < 0 || arrayEnd < 0) return steps;
                var inner = definitionJson.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
                var parts = inner.Split(',');
                foreach (var part in parts)
                {
                    var cleaned = part.Trim().Trim('"').Trim('\'');
                    if (!string.IsNullOrEmpty(cleaned)) steps.Add(cleaned);
                }
            }
            catch
            {
                // ignore parse errors
            }

            return steps;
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
