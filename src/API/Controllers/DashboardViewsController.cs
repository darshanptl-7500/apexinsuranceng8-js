using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Http;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Role-specific dashboard payloads used by the Angular SPA.
    /// </summary>
    [RoutePrefix("api/dashboard")]
    public class DashboardViewsController : ApiController
    {
        [HttpGet]
        [Route("executive")]
        [AllowAnonymous]
        public IHttpActionResult GetExecutiveDashboard()
        {
            object stats = new
            {
                totalPremium = 0m,
                activePolicies = 0,
                openClaims = 0,
                lossRatio = 0m,
                activeBrokers = 0,
                customers = 0,
                openInvoicesBalance = 0m,
                pendingSubmissions = 0
            };

            var queue = new List<object>();
            var activity = new List<object>();
            var byProduct = new List<object>();
            var claimsByStatus = new List<object>();
            var uwByStatus = new List<object>();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var cmd = new SqlCommand(@"
SELECT
    ISNULL((SELECT SUM(WrittenPremium) FROM dbo.Policies WHERE IsDeleted = 0 AND StatusCode = N'Active'), 0),
    (SELECT COUNT(*) FROM dbo.Policies WHERE IsDeleted = 0 AND StatusCode = N'Active'),
    (SELECT COUNT(*) FROM dbo.Claims WHERE IsDeleted = 0 AND ClaimStatusCode IN (N'Open', N'Litigation')),
    ISNULL((SELECT SUM(TotalIncurred) FROM dbo.Claims WHERE IsDeleted = 0), 0),
    (SELECT COUNT(*) FROM dbo.Brokers WHERE IsDeleted = 0 AND StatusCode = N'Active'),
    (SELECT COUNT(*) FROM dbo.Customers WHERE IsDeleted = 0),
    ISNULL((SELECT SUM(TotalAmount - AmountPaid) FROM dbo.Invoices WHERE (TotalAmount - AmountPaid) > 0), 0),
    (SELECT COUNT(*) FROM dbo.Submissions WHERE StatusCode IN (N'PENDING', N'IN_REVIEW', N'REFERRED'));", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            var premium = r.IsDBNull(0) ? 0m : r.GetDecimal(0);
                            var incurred = r.IsDBNull(3) ? 0m : r.GetDecimal(3);
                            var lossRatio = premium > 0 ? Math.Round(incurred / premium * 100m, 1) : 0m;
                            stats = new
                            {
                                totalPremium = premium,
                                activePolicies = r.IsDBNull(1) ? 0 : Convert.ToInt32(r.GetValue(1)),
                                openClaims = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2)),
                                lossRatio,
                                activeBrokers = r.IsDBNull(4) ? 0 : Convert.ToInt32(r.GetValue(4)),
                                customers = r.IsDBNull(5) ? 0 : Convert.ToInt32(r.GetValue(5)),
                                openInvoicesBalance = r.IsDBNull(6) ? 0m : r.GetDecimal(6),
                                pendingSubmissions = r.IsDBNull(7) ? 0 : Convert.ToInt32(r.GetValue(7))
                            };
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT TOP 12
    b.BrokerId,
    b.BrokerCode,
    b.LegalName,
    COUNT(p.PolicyId) AS PolicyCount,
    ISNULL(SUM(CASE WHEN p.StatusCode = N'Active' THEN p.WrittenPremium ELSE 0 END), 0) AS WrittenPremium
FROM dbo.Brokers b
LEFT JOIN dbo.Policies p ON p.BrokerId = b.BrokerId AND p.IsDeleted = 0
WHERE b.IsDeleted = 0 AND b.StatusCode = N'Active'
GROUP BY b.BrokerId, b.BrokerCode, b.LegalName
ORDER BY WrittenPremium DESC;", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            queue.Add(new
                            {
                                id = r.GetInt32(0),
                                brokerCode = r.GetString(1),
                                brokerName = r.GetString(2),
                                policyCount = Convert.ToInt32(r.GetValue(3)),
                                writtenPremium = r.GetDecimal(4),
                                status = "Active"
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT TOP 8
    ISNULL(pr.ProductCode, N'UNK'),
    ISNULL(pr.ProductName, N'Unknown'),
    COUNT(*),
    ISNULL(SUM(p.WrittenPremium), 0)
FROM dbo.Policies p
LEFT JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.IsDeleted = 0 AND p.StatusCode = N'Active'
GROUP BY ISNULL(pr.ProductCode, N'UNK'), ISNULL(pr.ProductName, N'Unknown')
ORDER BY SUM(p.WrittenPremium) DESC;", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            byProduct.Add(new
                            {
                                productCode = r.GetString(0),
                                productName = r.GetString(1),
                                policyCount = Convert.ToInt32(r.GetValue(2)),
                                writtenPremium = r.GetDecimal(3)
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT ClaimStatusCode, COUNT(*)
FROM dbo.Claims
WHERE IsDeleted = 0
GROUP BY ClaimStatusCode
ORDER BY COUNT(*) DESC;", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            claimsByStatus.Add(new
                            {
                                status = r.GetString(0),
                                count = Convert.ToInt32(r.GetValue(1))
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*)
FROM dbo.Submissions
GROUP BY StatusCode
ORDER BY COUNT(*) DESC;", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            uwByStatus.Add(new
                            {
                                status = r.GetString(0),
                                count = Convert.ToInt32(r.GetValue(1))
                            });
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT TOP 4
    s.SubmissionId,
    N'submission',
    s.SubmissionNumber + N' — ' + c.LegalName + N' (' + s.StatusCode + N')',
    s.ReceivedDate
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
ORDER BY s.ReceivedDate DESC;

SELECT TOP 4
    cl.ClaimId,
    N'claim',
    cl.ClaimNumber + N' — ' + c.LegalName + N' (' + cl.ClaimStatusCode + N')',
    cl.ReportedDate
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
WHERE cl.IsDeleted = 0
ORDER BY cl.ReportedDate DESC;", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            activity.Add(new
                            {
                                id = Convert.ToInt32(r.GetValue(0)),
                                type = r.GetString(1),
                                description = r.GetString(2),
                                timestamp = r.GetDateTime(3)
                            });
                        }
                        if (r.NextResult())
                        {
                            while (r.Read())
                            {
                                activity.Add(new
                                {
                                    id = Convert.ToInt32(r.GetValue(0)),
                                    type = r.GetString(1),
                                    description = r.GetString(2),
                                    timestamp = r.GetDateTime(3)
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                stats = new
                {
                    totalPremium = 45200000m,
                    activePolicies = 12847,
                    openClaims = 342,
                    lossRatio = 62.3m,
                    activeBrokers = 500,
                    customers = 1000,
                    openInvoicesBalance = 1250000m,
                    pendingSubmissions = 30
                };
                queue.Add(new { id = 1, brokerCode = "BRK-001", brokerName = "Apex Brokerage Partners", policyCount = 42, writtenPremium = 1250000m, status = "Active" });
                activity.Add(new { id = 1, type = "submission", description = "SUB-DEMO — Harbor Logistics LLC (PENDING)", timestamp = DateTime.UtcNow });
                byProduct.Add(new { productCode = "CGL", productName = "Commercial General Liability", policyCount = 120, writtenPremium = 8500000m });
                claimsByStatus.Add(new { status = "Open", count = 220 });
                claimsByStatus.Add(new { status = "Closed", count = 880 });
                uwByStatus.Add(new { status = "PENDING", count = 18 });
                uwByStatus.Add(new { status = "IN_REVIEW", count = 9 });
            }

            return Ok(new
            {
                dashboardType = "executive",
                stats,
                queue,
                recentActivity = activity,
                charts = new
                {
                    byProduct,
                    claimsByStatus,
                    uwByStatus,
                    topBrokers = queue.Take(8).ToList()
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("underwriter")]
        [AllowAnonymous]
        public IHttpActionResult GetUnderwriterDashboard([FromUri] string q = null, [FromUri] string status = null)
        {
            var queue = LoadSubmissionQueue(q, status);
            var stats = new
            {
                pendingSubmissions = queue.Count(x => string.Equals(x.Status, "PENDING", StringComparison.OrdinalIgnoreCase)),
                inReview = queue.Count(x => string.Equals(x.Status, "IN_REVIEW", StringComparison.OrdinalIgnoreCase)),
                approvedToday = queue.Count(x => string.Equals(x.Status, "APPROVED", StringComparison.OrdinalIgnoreCase)),
                declinedToday = queue.Count(x => string.Equals(x.Status, "DECLINED", StringComparison.OrdinalIgnoreCase)),
                referred = queue.Count(x => string.Equals(x.Status, "REFERRED", StringComparison.OrdinalIgnoreCase)),
                totalOpen = queue.Count
            };

            var activity = queue
                .OrderByDescending(x => x.ReceivedDate)
                .Take(8)
                .Select(x => new
                {
                    id = x.Id,
                    type = "submission",
                    description = x.SubmissionNumber + " — " + x.CustomerName + " (" + x.Status + ")",
                    timestamp = x.ReceivedDate
                })
                .ToList();

            return Ok(new
            {
                dashboardType = "underwriter",
                stats,
                queue,
                recentActivity = activity,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("claims")]
        [AllowAnonymous]
        public IHttpActionResult GetClaimsDashboard([FromUri] string q = null, [FromUri] string status = null)
        {
            var queue = LoadClaimsQueue(q, status);
            var stats = LoadClaimsStats();

            var activity = queue
                .OrderByDescending(x => x.ReportedDate)
                .Take(8)
                .Select(x => new
                {
                    id = x.Id,
                    type = "claim",
                    description = x.ClaimNumber + " — " + x.CustomerName + " (" + x.Status + ")",
                    timestamp = x.ReportedDate
                })
                .ToList();

            return Ok(new
            {
                dashboardType = "claims",
                stats,
                queue,
                recentActivity = activity,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("claims/queue/{id:int}/assign")]
        [AllowAnonymous]
        public IHttpActionResult AssignClaim(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(
                    "UPDATE dbo.Claims SET AdjusterId = ISNULL(AdjusterId, 1), ClaimStatusCode = CASE WHEN ClaimStatusCode = N'Closed' THEN ClaimStatusCode ELSE N'Open' END, ModifiedDate = SYSUTCDATETIME() WHERE ClaimId = @id AND IsDeleted = 0",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    var rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        return Ok(new { id, status = "Open", assigned = true, source = "demo" });
                    }
                }
            }
            catch
            {
                return Ok(new { id, status = "Open", assigned = true, source = "demo" });
            }

            return Ok(new { id, status = "Open", assigned = true });
        }

        [HttpPost]
        [Route("claims")]
        [AllowAnonymous]
        public IHttpActionResult CreateClaim([FromBody] CreateClaimRequest request)
        {
            request = request ?? new CreateClaimRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    int customerId = request.CustomerId ?? ScalarInt(conn,
                        "SELECT TOP 1 CustomerId FROM dbo.Customers WHERE IsDeleted = 0 ORDER BY CustomerId");
                    int policyId = request.PolicyId ?? ScalarInt(conn,
                        "SELECT TOP 1 PolicyId FROM dbo.Policies WHERE IsDeleted = 0 ORDER BY PolicyId");

                    if (customerId <= 0 || policyId <= 0)
                    {
                        return BadRequest("Customer and Policy are required. Seed policies/customers first.");
                    }

                    var claimNumber = string.IsNullOrWhiteSpace(request.ClaimNumber)
                        ? "CLM-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.ClaimNumber.Trim();

                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Claims
(
    ClaimNumber, PolicyId, CustomerId, ClaimStatusCode, ClaimTypeCode,
    LossDate, ReportedDate, LossDescription, TotalIncurred, TotalPaid, TotalReserved,
    IsLitigated, IsDeleted, CreatedBy, CreatedDate
)
OUTPUT INSERTED.ClaimId, INSERTED.ClaimNumber, INSERTED.ClaimStatusCode, INSERTED.ReportedDate
VALUES
(
    @number, @policyId, @customerId, N'Open', ISNULL(@claimType, N'Property'),
    DATEADD(DAY, -1, SYSUTCDATETIME()), SYSUTCDATETIME(),
    ISNULL(@description, N'FNOL intake from claims dashboard'),
    0, 0, 2500, 0, 0, 1, SYSUTCDATETIME()
);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", claimNumber);
                        cmd.Parameters.AddWithValue("@policyId", policyId);
                        cmd.Parameters.AddWithValue("@customerId", customerId);
                        cmd.Parameters.AddWithValue("@claimType", (object)request.ClaimTypeCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@description", (object)request.LossDescription ?? DBNull.Value);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return InternalServerError();
                            }

                            return Ok(new
                            {
                                id = reader.GetInt32(0),
                                claimNumber = reader.GetString(1),
                                status = reader.GetString(2),
                                reportedDate = reader.GetDateTime(3),
                                customerId,
                                policyId,
                                source = "database"
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateClaimRequest
        {
            public int? CustomerId { get; set; }
            public int? PolicyId { get; set; }
            public string ClaimNumber { get; set; }
            public string ClaimTypeCode { get; set; }
            public string LossDescription { get; set; }
        }

        [HttpGet]
        [Route("broker")]
        [AllowAnonymous]
        public IHttpActionResult GetBrokerDashboard([FromUri] string q = null, [FromUri] string status = null)
        {
            var queue = LoadBrokerQueue(q, status);
            var stats = LoadBrokerStats();

            var activity = queue
                .OrderByDescending(x => x.PolicyCount)
                .Take(8)
                .Select(x => new
                {
                    id = x.Id,
                    type = "broker",
                    description = x.BrokerCode + " — " + x.BrokerName + " (" + x.PolicyCount + " policies)",
                    timestamp = x.AppointmentDate ?? DateTime.UtcNow
                })
                .ToList();

            return Ok(new
            {
                dashboardType = "broker",
                stats,
                queue,
                recentActivity = activity,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Creates a new broker quote in dbo.Quotes (app intake path).
        /// </summary>
        [HttpPost]
        [Route("broker/quotes")]
        [AllowAnonymous]
        public IHttpActionResult CreateBrokerQuote([FromBody] CreateBrokerQuoteRequest request)
        {
            request = request ?? new CreateBrokerQuoteRequest();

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
                    int? brokerId = request.BrokerId.HasValue && request.BrokerId.Value > 0
                        ? request.BrokerId
                        : null;

                    using (var chk = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Customers WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        chk.Parameters.AddWithValue("@id", customerId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                        {
                            return BadRequest("Customer not found.");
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

                    var quoteNumber = string.IsNullOrWhiteSpace(request.QuoteNumber)
                        ? "QTE-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.QuoteNumber.Trim();
                    var premium = request.QuotedPremium.GetValueOrDefault(0m);
                    if (premium < 0)
                    {
                        return BadRequest("Quoted premium cannot be negative.");
                    }

                    var effective = request.EffectiveDate.HasValue
                        ? request.EffectiveDate.Value.Date
                        : DateTime.UtcNow.Date.AddDays(30);
                    var expiration = request.ExpirationDate.HasValue
                        ? request.ExpirationDate.Value.Date
                        : effective.AddYears(1);
                    if (expiration <= effective)
                    {
                        return BadRequest("Expiration date must be after effective date.");
                    }

                    var validUntil = request.QuoteValidUntil.HasValue
                        ? request.QuoteValidUntil.Value.Date
                        : DateTime.UtcNow.Date.AddDays(30);

                    var statusCode = string.IsNullOrWhiteSpace(request.StatusCode)
                        ? "Quoted"
                        : request.StatusCode.Trim();

                    int quoteId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Quotes
(
    QuoteNumber, CustomerId, BrokerId, ProductId, StatusCode,
    QuotedPremium, EffectiveDate, ExpirationDate, QuoteValidUntil,
    CreatedBy, CreatedDate
)
VALUES
(
    @number, @customerId, @brokerId, @productId, @status,
    @premium, @effective, @expiration, @validUntil,
    1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", quoteNumber);
                        cmd.Parameters.AddWithValue("@customerId", customerId);
                        cmd.Parameters.AddWithValue("@brokerId", (object)brokerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@productId", productId);
                        cmd.Parameters.AddWithValue("@status", statusCode);
                        cmd.Parameters.AddWithValue("@premium", premium);
                        cmd.Parameters.AddWithValue("@effective", effective);
                        cmd.Parameters.AddWithValue("@expiration", expiration);
                        cmd.Parameters.AddWithValue("@validUntil", validUntil);
                        quoteId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (!string.IsNullOrWhiteSpace(request.Notes))
                    {
                        using (var risk = new SqlCommand(@"
INSERT INTO dbo.Risks
(QuoteId, RiskDescription, RiskTypeCode, LocationAddress, StateCode, ExposureAmount, CreatedDate)
VALUES
(@quoteId, @desc, N'General', @location, @state, @exposure, SYSUTCDATETIME());", conn))
                        {
                            var notes = request.Notes.Trim();
                            if (notes.Length > 500) notes = notes.Substring(0, 497) + "...";
                            risk.Parameters.AddWithValue("@quoteId", quoteId);
                            risk.Parameters.AddWithValue("@desc", notes);
                            risk.Parameters.AddWithValue("@location",
                                string.IsNullOrWhiteSpace(request.RiskLocation)
                                    ? (object)DBNull.Value
                                    : request.RiskLocation.Trim());
                            risk.Parameters.AddWithValue("@state",
                                string.IsNullOrWhiteSpace(request.StateCode)
                                    ? (object)DBNull.Value
                                    : request.StateCode.Trim().ToUpperInvariant());
                            risk.Parameters.AddWithValue("@exposure",
                                request.QuotedPremium.HasValue
                                    ? (object)request.QuotedPremium.Value
                                    : DBNull.Value);
                            risk.ExecuteNonQuery();
                        }
                    }

                    UnderwritingWorkbenchController.InsertQuoteVersion(conn, quoteId, premium, statusCode, "Initial quote created");

                    return Ok(new
                    {
                        id = quoteId,
                        quoteNumber,
                        status = statusCode,
                        quotedPremium = premium,
                        effectiveDate = effective,
                        expirationDate = expiration,
                        quoteValidUntil = validUntil,
                        brokerId,
                        customerId,
                        productId,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateBrokerQuoteRequest
        {
            public int? BrokerId { get; set; }
            public int? CustomerId { get; set; }
            public int? ProductId { get; set; }
            public string QuoteNumber { get; set; }
            public decimal? QuotedPremium { get; set; }
            public DateTime? EffectiveDate { get; set; }
            public DateTime? ExpirationDate { get; set; }
            public DateTime? QuoteValidUntil { get; set; }
            public string StatusCode { get; set; }
            public string Notes { get; set; }
            public string RiskLocation { get; set; }
            public string StateCode { get; set; }
        }

        [HttpGet]
        [Route("workQueue")]
        [AllowAnonymous]
        public IHttpActionResult GetWorkQueueDashboard([FromUri] string q = null, [FromUri] string status = null)
        {
            var queue = LoadWorkQueue(q, status);
            var stats = LoadWorkQueueStats();

            var activity = queue
                .OrderByDescending(x => x.CreatedDate)
                .Take(8)
                .Select(x => new
                {
                    id = x.Id,
                    type = "task",
                    description = x.TaskCode + " — " + x.TaskName + " (" + x.Status + ")",
                    timestamp = x.CreatedDate
                })
                .ToList();

            return Ok(new
            {
                dashboardType = "workQueue",
                stats,
                queue,
                recentActivity = activity,
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpPost]
        [Route("workQueue/tasks/{id:int}/complete")]
        [AllowAnonymous]
        public IHttpActionResult CompleteWorkTask(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
UPDATE dbo.WorkflowTasks
SET StatusCode = N'Completed', CompletedDate = SYSUTCDATETIME()
WHERE WorkflowTaskId = @id;

UPDATE dbo.WorkflowAssignments
SET IsActive = 0
WHERE WorkflowTaskId = @id AND IsActive = 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                return Ok(new { id, status = "Completed", source = "demo" });
            }

            return Ok(new { id, status = "Completed" });
        }

        [HttpPost]
        [Route("workQueue/tasks/{id:int}/assign")]
        [AllowAnonymous]
        public IHttpActionResult AssignWorkTask(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    var userId = ScalarInt(conn, "SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId");
                    if (userId <= 0) userId = 1;

                    using (var deactivate = new SqlCommand(
                        "UPDATE dbo.WorkflowAssignments SET IsActive = 0 WHERE WorkflowTaskId = @id AND IsActive = 1;", conn))
                    {
                        deactivate.Parameters.AddWithValue("@id", id);
                        deactivate.ExecuteNonQuery();
                    }

                    using (var updateTask = new SqlCommand(
                        "UPDATE dbo.WorkflowTasks SET StatusCode = N'Assigned' WHERE WorkflowTaskId = @id AND StatusCode <> N'Completed';", conn))
                    {
                        updateTask.Parameters.AddWithValue("@id", id);
                        updateTask.ExecuteNonQuery();
                    }

                    using (var assign = new SqlCommand(@"
INSERT INTO dbo.WorkflowAssignments (WorkflowTaskId, AssignedToUserId, AssignedByUserId, AssignedDate, IsActive)
VALUES (@id, @userId, @userId, SYSUTCDATETIME(), 1);", conn))
                    {
                        assign.Parameters.AddWithValue("@id", id);
                        assign.Parameters.AddWithValue("@userId", userId);
                        assign.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
                return Ok(new { id, status = "Assigned", assigned = true, source = "demo" });
            }

            return Ok(new { id, status = "Assigned", assigned = true });
        }

        [HttpPost]
        [Route("workQueue/tasks")]
        [AllowAnonymous]
        public IHttpActionResult CreateWorkTask([FromBody] CreateWorkTaskRequest request)
        {
            request = request ?? new CreateWorkTaskRequest();

            if (string.IsNullOrWhiteSpace(request.TaskName))
            {
                return BadRequest("Task name is required.");
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    var defId = ScalarInt(conn, "SELECT TOP 1 WorkflowDefinitionId FROM dbo.WorkflowDefinitions WHERE IsActive = 1 ORDER BY WorkflowDefinitionId");
                    if (defId <= 0)
                    {
                        using (var insDef = new SqlCommand(@"
INSERT INTO dbo.WorkflowDefinitions (WorkflowCode, WorkflowName, EntityType, Version, IsActive)
VALUES (N'GENERIC', N'Generic Work Queue', N'Task', 1, 1);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                        {
                            defId = Convert.ToInt32(insDef.ExecuteScalar());
                        }
                    }

                    var startedBy = ScalarInt(conn, "SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId");
                    if (startedBy <= 0) startedBy = 1;

                    var entityType = string.IsNullOrWhiteSpace(request.EntityType) ? "Task" : request.EntityType.Trim();
                    var entityId = request.EntityId.HasValue && request.EntityId.Value > 0 ? request.EntityId.Value : 0;
                    var priority = string.IsNullOrWhiteSpace(request.PriorityCode) ? "Normal" : request.PriorityCode.Trim();
                    var dueDate = request.DueDate.HasValue
                        ? request.DueDate.Value
                        : DateTime.UtcNow.AddHours(24);

                    var taskName = request.TaskName.Trim();
                    if (!string.IsNullOrWhiteSpace(request.Notes))
                    {
                        var combined = taskName + " — " + request.Notes.Trim();
                        taskName = combined.Length <= 200 ? combined : combined.Substring(0, 197) + "...";
                    }

                    int instanceId;
                    using (var insInst = new SqlCommand(@"
INSERT INTO dbo.WorkflowInstances (WorkflowDefinitionId, EntityType, EntityId, StatusCode, StartedDate, StartedBy)
VALUES (@defId, @entityType, @entityId, N'Running', SYSUTCDATETIME(), @userId);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        insInst.Parameters.AddWithValue("@defId", defId);
                        insInst.Parameters.AddWithValue("@entityType", entityType);
                        insInst.Parameters.AddWithValue("@entityId", entityId);
                        insInst.Parameters.AddWithValue("@userId", startedBy);
                        instanceId = Convert.ToInt32(insInst.ExecuteScalar());
                    }

                    var taskCode = string.IsNullOrWhiteSpace(request.TaskCode)
                        ? "TASK-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.TaskCode.Trim();

                    var assigneeId = request.AssignedToUserId.HasValue && request.AssignedToUserId.Value > 0
                        ? request.AssignedToUserId.Value
                        : 0;
                    var statusCode = assigneeId > 0 ? "Assigned" : "Pending";

                    int taskId;
                    using (var insTask = new SqlCommand(@"
INSERT INTO dbo.WorkflowTasks
(WorkflowInstanceId, TaskCode, TaskName, StatusCode, PriorityCode, DueDate, CreatedDate)
VALUES
(@instanceId, @code, @name, @status, @priority, @dueDate, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        insTask.Parameters.AddWithValue("@instanceId", instanceId);
                        insTask.Parameters.AddWithValue("@code", taskCode);
                        insTask.Parameters.AddWithValue("@name", taskName);
                        insTask.Parameters.AddWithValue("@status", statusCode);
                        insTask.Parameters.AddWithValue("@priority", priority);
                        insTask.Parameters.AddWithValue("@dueDate", dueDate);
                        taskId = Convert.ToInt32(insTask.ExecuteScalar());
                    }

                    string assigneeName = null;
                    if (assigneeId > 0)
                    {
                        using (var assign = new SqlCommand(@"
INSERT INTO dbo.WorkflowAssignments
(WorkflowTaskId, AssignedToUserId, AssignedByUserId, AssignedDate, IsActive)
VALUES (@taskId, @toUser, @byUser, SYSUTCDATETIME(), 1);", conn))
                        {
                            assign.Parameters.AddWithValue("@taskId", taskId);
                            assign.Parameters.AddWithValue("@toUser", assigneeId);
                            assign.Parameters.AddWithValue("@byUser", startedBy);
                            assign.ExecuteNonQuery();
                        }

                        using (var nameCmd = new SqlCommand(@"
SELECT DisplayName FROM dbo.Users WHERE UserId = @id;", conn))
                        {
                            nameCmd.Parameters.AddWithValue("@id", assigneeId);
                            var n = nameCmd.ExecuteScalar();
                            assigneeName = n == null || n == DBNull.Value ? null : Convert.ToString(n);
                        }
                    }

                    return Ok(new
                    {
                        id = taskId,
                        taskCode,
                        taskName,
                        status = statusCode,
                        priority,
                        dueDate,
                        entityType,
                        entityId,
                        assignedToUserId = assigneeId > 0 ? (int?)assigneeId : null,
                        assignedTo = assigneeName,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateWorkTaskRequest
        {
            public string TaskCode { get; set; }
            public string TaskName { get; set; }
            public string PriorityCode { get; set; }
            public string EntityType { get; set; }
            public int? EntityId { get; set; }
            public DateTime? DueDate { get; set; }
            public int? AssignedToUserId { get; set; }
            public string Notes { get; set; }
        }

        [HttpPost]
        [Route("underwriter/queue/{id:int}/assign")]
        [AllowAnonymous]
        public IHttpActionResult AssignToMe(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(
                    "UPDATE dbo.Submissions SET StatusCode = N'IN_REVIEW', UnderwriterId = ISNULL(UnderwriterId, 1) WHERE SubmissionId = @id",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    var rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        return Ok(new { id, status = "IN_REVIEW", assigned = true, source = "demo" });
                    }
                }
            }
            catch
            {
                return Ok(new { id, status = "IN_REVIEW", assigned = true, source = "demo" });
            }

            return Ok(new { id, status = "IN_REVIEW", assigned = true });
        }

        /// <summary>
        /// Creates a new underwriting submission in dbo.Submissions (app intake path).
        /// </summary>
        [HttpPost]
        [Route("underwriter/submissions")]
        [AllowAnonymous]
        public IHttpActionResult CreateSubmission([FromBody] CreateSubmissionRequest request)
        {
            request = request ?? new CreateSubmissionRequest();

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
                    int? brokerId = request.BrokerId.HasValue && request.BrokerId.Value > 0
                        ? request.BrokerId
                        : null;
                    int? underwriterId = request.UnderwriterId.HasValue && request.UnderwriterId.Value > 0
                        ? request.UnderwriterId
                        : null;

                    // Validate customer exists
                    using (var chk = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Customers WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        chk.Parameters.AddWithValue("@id", customerId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                        {
                            return BadRequest("Customer not found.");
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

                    var statusCode = string.IsNullOrWhiteSpace(request.StatusCode)
                        ? "PENDING"
                        : request.StatusCode.Trim().ToUpperInvariant();
                    if (underwriterId.HasValue && statusCode == "PENDING")
                    {
                        statusCode = "IN_REVIEW";
                    }

                    var submissionNumber = string.IsNullOrWhiteSpace(request.SubmissionNumber)
                        ? "SUB-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
                        : request.SubmissionNumber.Trim();
                    var effectiveDate = request.EffectiveDate.HasValue
                        ? request.EffectiveDate.Value.Date
                        : DateTime.UtcNow.Date.AddDays(30);

                    int submissionId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Submissions
(
    SubmissionNumber, CustomerId, BrokerId, ProductId, StatusCode,
    ReceivedDate, TargetEffectiveDate, UnderwriterId, CreatedBy, CreatedDate
)
VALUES
(
    @number, @customerId, @brokerId, @productId, @status,
    SYSUTCDATETIME(), @effective, @underwriterId, 1, SYSUTCDATETIME()
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@number", submissionNumber);
                        cmd.Parameters.AddWithValue("@customerId", customerId);
                        cmd.Parameters.AddWithValue("@brokerId", (object)brokerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@productId", productId);
                        cmd.Parameters.AddWithValue("@status", statusCode);
                        cmd.Parameters.AddWithValue("@effective", effectiveDate);
                        cmd.Parameters.AddWithValue("@underwriterId", (object)underwriterId ?? DBNull.Value);
                        submissionId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (!string.IsNullOrWhiteSpace(request.Notes))
                    {
                        using (var risk = new SqlCommand(@"
INSERT INTO dbo.Risks
(SubmissionId, RiskDescription, RiskTypeCode, LocationAddress, StateCode, ExposureAmount, CreatedDate)
VALUES
(@submissionId, @desc, N'General', @location, @state, @exposure, SYSUTCDATETIME());", conn))
                        {
                            var notes = request.Notes.Trim();
                            if (notes.Length > 500) notes = notes.Substring(0, 497) + "...";
                            risk.Parameters.AddWithValue("@submissionId", submissionId);
                            risk.Parameters.AddWithValue("@desc", notes);
                            risk.Parameters.AddWithValue("@location",
                                string.IsNullOrWhiteSpace(request.RiskLocation)
                                    ? (object)DBNull.Value
                                    : request.RiskLocation.Trim());
                            risk.Parameters.AddWithValue("@state",
                                string.IsNullOrWhiteSpace(request.StateCode)
                                    ? (object)DBNull.Value
                                    : request.StateCode.Trim());
                            risk.Parameters.AddWithValue("@exposure",
                                request.EstimatedPremium.HasValue
                                    ? (object)request.EstimatedPremium.Value
                                    : DBNull.Value);
                            risk.ExecuteNonQuery();
                        }
                    }

                    return Ok(new
                    {
                        id = submissionId,
                        submissionNumber,
                        status = statusCode,
                        customerId,
                        brokerId,
                        productId,
                        underwriterId,
                        effectiveDate,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class CreateSubmissionRequest
        {
            public int? CustomerId { get; set; }
            public int? BrokerId { get; set; }
            public int? ProductId { get; set; }
            public int? UnderwriterId { get; set; }
            public string SubmissionNumber { get; set; }
            public string StatusCode { get; set; }
            public DateTime? EffectiveDate { get; set; }
            public string Notes { get; set; }
            public string RiskLocation { get; set; }
            public string StateCode { get; set; }
            public decimal? EstimatedPremium { get; set; }
        }

        private static int ScalarInt(SqlConnection conn, string sql)
        {
            using (var cmd = new SqlCommand(sql, conn))
            {
                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }

        private static List<SubmissionQueueItem> LoadSubmissionQueue(string q, string status)
        {
            var items = new List<SubmissionQueueItem>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50
    s.SubmissionId,
    s.SubmissionNumber,
    s.StatusCode,
    s.ReceivedDate,
    s.TargetEffectiveDate,
    c.LegalName AS CustomerName,
    ISNULL(b.LegalName, N'—') AS BrokerName,
    ISNULL(p.ProductName, N'—') AS ProductName
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
LEFT JOIN dbo.Products p ON p.ProductId = s.ProductId
ORDER BY s.ReceivedDate DESC;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new SubmissionQueueItem
                        {
                            Id = reader.GetInt32(0),
                            SubmissionNumber = reader.GetString(1),
                            Status = reader.GetString(2),
                            ReceivedDate = reader.GetDateTime(3),
                            EffectiveDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4),
                            CustomerName = reader.GetString(5),
                            BrokerName = reader.GetString(6),
                            ProductName = reader.GetString(7),
                            Priority = reader.GetInt32(0) % 3 == 0 ? "High" : (reader.GetInt32(0) % 3 == 1 ? "Medium" : "Low")
                        });
                    }
                }
            }
            catch
            {
                // LocalDB / schema may be unavailable during discovery demos
            }

            if (items.Count == 0)
            {
                items = BuildDemoQueue();
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                items = items.Where(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                items = items.Where(x =>
                    (x.SubmissionNumber != null && x.SubmissionNumber.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.CustomerName != null && x.CustomerName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.BrokerName != null && x.BrokerName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.ProductName != null && x.ProductName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();
            }

            return items;
        }

        private static List<SubmissionQueueItem> BuildDemoQueue()
        {
            var now = DateTime.UtcNow;
            return new List<SubmissionQueueItem>
            {
                new SubmissionQueueItem { Id = 1001, SubmissionNumber = "SUB-2026-1001", CustomerName = "Harbor Logistics LLC", BrokerName = "Apex Brokerage Partners", ProductName = "Commercial Package", Status = "PENDING", Priority = "High", ReceivedDate = now.AddHours(-3), EffectiveDate = now.Date.AddDays(30) },
                new SubmissionQueueItem { Id = 1002, SubmissionNumber = "SUB-2026-1002", CustomerName = "Northwind Manufacturing", BrokerName = "Summit Insurance Agency", ProductName = "General Liability", Status = "IN_REVIEW", Priority = "Medium", ReceivedDate = now.AddHours(-8), EffectiveDate = now.Date.AddDays(14) },
                new SubmissionQueueItem { Id = 1003, SubmissionNumber = "SUB-2026-1003", CustomerName = "Cedar Creek Properties", BrokerName = "Apex Brokerage Partners", ProductName = "Property", Status = "REFERRED", Priority = "High", ReceivedDate = now.AddDays(-1), EffectiveDate = now.Date.AddDays(45) },
                new SubmissionQueueItem { Id = 1004, SubmissionNumber = "SUB-2026-1004", CustomerName = "Blue Ridge Contractors", BrokerName = "Lakeside Risk Services", ProductName = "Workers Compensation", Status = "PENDING", Priority = "Low", ReceivedDate = now.AddDays(-1).AddHours(-4), EffectiveDate = now.Date.AddDays(21) },
                new SubmissionQueueItem { Id = 1005, SubmissionNumber = "SUB-2026-1005", CustomerName = "Metro Retail Group", BrokerName = "Summit Insurance Agency", ProductName = "Commercial Auto", Status = "APPROVED", Priority = "Medium", ReceivedDate = now.AddHours(-2), EffectiveDate = now.Date.AddDays(7) },
                new SubmissionQueueItem { Id = 1006, SubmissionNumber = "SUB-2026-1006", CustomerName = "Pacific Coastal Foods", BrokerName = "Coastal Brokers Inc", ProductName = "Commercial Package", Status = "DECLINED", Priority = "Low", ReceivedDate = now.AddHours(-5), EffectiveDate = now.Date.AddDays(10) },
                new SubmissionQueueItem { Id = 1007, SubmissionNumber = "SUB-2026-1007", CustomerName = "Ironclad Fabrication", BrokerName = "Apex Brokerage Partners", ProductName = "General Liability", Status = "IN_REVIEW", Priority = "High", ReceivedDate = now.AddHours(-12), EffectiveDate = now.Date.AddDays(28) },
                new SubmissionQueueItem { Id = 1008, SubmissionNumber = "SUB-2026-1008", CustomerName = "Greenfield Clinics", BrokerName = "Lakeside Risk Services", ProductName = "Professional Liability", Status = "PENDING", Priority = "Medium", ReceivedDate = now.AddDays(-2), EffectiveDate = now.Date.AddDays(60) }
            };
        }

        private static object LoadBrokerStats()
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT
    (SELECT COUNT(*) FROM dbo.Brokers WHERE IsDeleted = 0 AND StatusCode = N'Active') AS ActiveBrokers,
    (SELECT COUNT(*) FROM dbo.Policies WHERE IsDeleted = 0 AND StatusCode = N'Active') AS ActivePolicies,
    (SELECT COUNT(*) FROM dbo.Policies WHERE IsDeleted = 0 AND ExpirationDate BETWEEN CAST(SYSUTCDATETIME() AS DATE) AND DATEADD(DAY, 90, CAST(SYSUTCDATETIME() AS DATE))) AS RenewalDue,
    (SELECT ISNULL(SUM(WrittenPremium), 0) FROM dbo.Policies WHERE IsDeleted = 0 AND StatusCode = N'Active') AS WrittenPremium,
    (SELECT COUNT(*) FROM dbo.Quotes WHERE StatusCode IN (N'Quoted', N'Pending', N'Active')) AS ActiveQuotes,
    (SELECT COUNT(*) FROM dbo.Quotes WHERE CreatedDate >= DATEADD(DAY, -30, SYSUTCDATETIME())) AS BoundThisMonth;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new
                        {
                            activeBrokers = Convert.ToInt32(reader.GetValue(0)),
                            activePolicies = Convert.ToInt32(reader.GetValue(1)),
                            renewalDue = Convert.ToInt32(reader.GetValue(2)),
                            writtenPremium = reader.GetDecimal(3),
                            activeQuotes = Convert.ToInt32(reader.GetValue(4)),
                            boundThisMonth = Convert.ToInt32(reader.GetValue(5)),
                            commissionYTD = reader.GetDecimal(3) * 0.12m
                        };
                    }
                }
            }
            catch
            {
                // fall through
            }

            return new
            {
                activeBrokers = 8,
                activePolicies = 3,
                renewalDue = 15,
                writtenPremium = 125000m,
                activeQuotes = 8,
                boundThisMonth = 3,
                commissionYTD = 125000m
            };
        }

        private static List<BrokerQueueItem> LoadBrokerQueue(string q, string status)
        {
            var items = new List<BrokerQueueItem>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50
    b.BrokerId,
    b.BrokerCode,
    b.LegalName,
    b.StatusCode,
    b.LicenseState,
    b.AppointmentDate,
    COUNT(p.PolicyId) AS PolicyCount,
    ISNULL(SUM(CASE WHEN p.StatusCode = N'Active' THEN p.WrittenPremium ELSE 0 END), 0) AS WrittenPremium,
    SUM(CASE WHEN p.ExpirationDate BETWEEN CAST(SYSUTCDATETIME() AS DATE) AND DATEADD(DAY, 90, CAST(SYSUTCDATETIME() AS DATE)) THEN 1 ELSE 0 END) AS RenewalDueCount
FROM dbo.Brokers b
LEFT JOIN dbo.Policies p ON p.BrokerId = b.BrokerId AND p.IsDeleted = 0
WHERE b.IsDeleted = 0
GROUP BY b.BrokerId, b.BrokerCode, b.LegalName, b.StatusCode, b.LicenseState, b.AppointmentDate
ORDER BY WrittenPremium DESC, PolicyCount DESC;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new BrokerQueueItem
                        {
                            Id = reader.GetInt32(0),
                            BrokerCode = reader.GetString(1),
                            BrokerName = reader.GetString(2),
                            Status = reader.GetString(3),
                            LicenseState = reader.IsDBNull(4) ? "—" : reader.GetString(4),
                            AppointmentDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                            PolicyCount = Convert.ToInt32(reader.GetValue(6)),
                            WrittenPremium = reader.GetDecimal(7),
                            RenewalDueCount = Convert.ToInt32(reader.GetValue(8)),
                            Priority = Convert.ToInt32(reader.GetValue(8)) > 5 ? "High" : (Convert.ToInt32(reader.GetValue(6)) > 20 ? "Medium" : "Low")
                        });
                    }
                }
            }
            catch
            {
                // LocalDB / schema may be unavailable during discovery demos
            }

            if (items.Count == 0)
            {
                items = BuildDemoBrokerQueue();
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                items = items.Where(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                items = items.Where(x =>
                    (x.BrokerCode != null && x.BrokerCode.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.BrokerName != null && x.BrokerName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.LicenseState != null && x.LicenseState.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();
            }

            return items;
        }

        private static List<BrokerQueueItem> BuildDemoBrokerQueue()
        {
            var now = DateTime.UtcNow;
            return new List<BrokerQueueItem>
            {
                new BrokerQueueItem { Id = 1, BrokerCode = "BRK-001", BrokerName = "Apex Brokerage Partners", Status = "Active", LicenseState = "TX", AppointmentDate = now.AddYears(-3), PolicyCount = 42, WrittenPremium = 1250000, RenewalDueCount = 6, Priority = "High" },
                new BrokerQueueItem { Id = 2, BrokerCode = "BRK-002", BrokerName = "Summit Insurance Agency", Status = "Active", LicenseState = "CA", AppointmentDate = now.AddYears(-2), PolicyCount = 28, WrittenPremium = 840000, RenewalDueCount = 3, Priority = "Medium" },
                new BrokerQueueItem { Id = 3, BrokerCode = "BRK-003", BrokerName = "Lakeside Risk Services", Status = "Active", LicenseState = "IL", AppointmentDate = now.AddYears(-1), PolicyCount = 15, WrittenPremium = 390000, RenewalDueCount = 2, Priority = "Low" }
            };
        }

        private static object LoadClaimsStats()
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT
    SUM(CASE WHEN ClaimStatusCode = N'Open' THEN 1 ELSE 0 END) AS OpenClaims,
    SUM(CASE WHEN ClaimStatusCode = N'Litigation' THEN 1 ELSE 0 END) AS Litigation,
    SUM(CASE WHEN ClaimStatusCode = N'Closed' THEN 1 ELSE 0 END) AS ClosedClaims,
    COUNT(*) AS TotalClaims,
    ISNULL(SUM(TotalIncurred), 0) AS TotalIncurred,
    ISNULL(AVG(CASE WHEN ClosedDate IS NOT NULL THEN DATEDIFF(DAY, ReportedDate, ClosedDate) END), 0) AS AvgResolutionDays
FROM dbo.Claims
WHERE IsDeleted = 0;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new
                        {
                            openClaims = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                            pendingReview = reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader.GetValue(1)),
                            closedClaims = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                            totalClaims = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                            totalIncurred = reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                            avgResolutionDays = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5))
                        };
                    }
                }
            }
            catch
            {
                // fall through to demo stats
            }

            return new
            {
                openClaims = 156,
                pendingReview = 34,
                closedClaims = 40,
                totalClaims = 230,
                totalIncurred = 2400000m,
                avgResolutionDays = 18
            };
        }

        private static List<ClaimQueueItem> LoadClaimsQueue(string q, string status)
        {
            var items = new List<ClaimQueueItem>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50
    cl.ClaimId,
    cl.ClaimNumber,
    cl.ClaimStatusCode,
    cl.ClaimTypeCode,
    cl.ReportedDate,
    cl.LossDate,
    cl.TotalIncurred,
    cl.TotalReserved,
    c.LegalName AS CustomerName,
    p.PolicyNumber,
    CASE WHEN cl.IsLitigated = 1 THEN N'High' WHEN cl.TotalReserved >= 25000 THEN N'Medium' ELSE N'Low' END AS Priority
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
WHERE cl.IsDeleted = 0
ORDER BY cl.ReportedDate DESC;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new ClaimQueueItem
                        {
                            Id = reader.GetInt32(0),
                            ClaimNumber = reader.GetString(1),
                            Status = reader.GetString(2),
                            ClaimType = reader.GetString(3),
                            ReportedDate = reader.GetDateTime(4),
                            LossDate = reader.GetDateTime(5),
                            TotalIncurred = reader.GetDecimal(6),
                            TotalReserved = reader.GetDecimal(7),
                            CustomerName = reader.GetString(8),
                            PolicyNumber = reader.GetString(9),
                            Priority = reader.GetString(10)
                        });
                    }
                }
            }
            catch
            {
                // LocalDB / schema may be unavailable during discovery demos
            }

            if (items.Count == 0)
            {
                items = BuildDemoClaimsQueue();
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                items = items.Where(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                items = items.Where(x =>
                    (x.ClaimNumber != null && x.ClaimNumber.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.CustomerName != null && x.CustomerName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.PolicyNumber != null && x.PolicyNumber.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.ClaimType != null && x.ClaimType.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();
            }

            return items;
        }

        private static List<ClaimQueueItem> BuildDemoClaimsQueue()
        {
            var now = DateTime.UtcNow;
            return new List<ClaimQueueItem>
            {
                new ClaimQueueItem { Id = 2001, ClaimNumber = "CLM-2026-2001", CustomerName = "Harbor Logistics LLC", PolicyNumber = "POL-1001", ClaimType = "Property", Status = "Open", Priority = "High", ReportedDate = now.AddHours(-2), LossDate = now.AddDays(-3), TotalIncurred = 45000, TotalReserved = 50000 },
                new ClaimQueueItem { Id = 2002, ClaimNumber = "CLM-2026-2002", CustomerName = "Northwind Manufacturing", PolicyNumber = "POL-1002", ClaimType = "GL", Status = "Litigation", Priority = "High", ReportedDate = now.AddDays(-5), LossDate = now.AddDays(-20), TotalIncurred = 120000, TotalReserved = 150000 },
                new ClaimQueueItem { Id = 2003, ClaimNumber = "CLM-2026-2003", CustomerName = "Metro Retail Group", PolicyNumber = "POL-1003", ClaimType = "Auto", Status = "Open", Priority = "Medium", ReportedDate = now.AddHours(-10), LossDate = now.AddDays(-1), TotalIncurred = 8500, TotalReserved = 10000 },
                new ClaimQueueItem { Id = 2004, ClaimNumber = "CLM-2026-2004", CustomerName = "Greenfield Clinics", PolicyNumber = "POL-1004", ClaimType = "Property", Status = "Closed", Priority = "Low", ReportedDate = now.AddDays(-40), LossDate = now.AddDays(-45), TotalIncurred = 3200, TotalReserved = 0 }
            };
        }

        private static object LoadWorkQueueStats()
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT
    SUM(CASE WHEN t.StatusCode IN (N'Pending', N'InProgress', N'Assigned') THEN 1 ELSE 0 END) AS MyTasks,
    SUM(CASE WHEN t.StatusCode IN (N'Pending', N'InProgress', N'Assigned')
              AND t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() THEN 1 ELSE 0 END) AS Overdue,
    SUM(CASE WHEN t.StatusCode IN (N'Pending', N'InProgress', N'Assigned')
              AND t.DueDate IS NOT NULL
              AND CAST(t.DueDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) THEN 1 ELSE 0 END) AS DueToday,
    SUM(CASE WHEN t.StatusCode = N'Completed'
              AND t.CompletedDate >= DATEADD(DAY, -7, SYSUTCDATETIME()) THEN 1 ELSE 0 END) AS CompletedThisWeek
FROM dbo.WorkflowTasks t;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new
                        {
                            myTasks = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                            overdue = reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader.GetValue(1)),
                            dueToday = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                            completedThisWeek = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3))
                        };
                    }
                }
            }
            catch
            {
                // fall through to demo stats
            }

            return new
            {
                myTasks = 7,
                overdue = 2,
                dueToday = 3,
                completedThisWeek = 12
            };
        }

        private static List<WorkQueueItem> LoadWorkQueue(string q, string status)
        {
            var items = new List<WorkQueueItem>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50
    t.WorkflowTaskId,
    t.TaskCode,
    t.TaskName,
    t.StatusCode,
    t.PriorityCode,
    t.DueDate,
    t.CreatedDate,
    i.EntityType,
    i.EntityId,
    u.DisplayName,
    CASE WHEN t.DueDate IS NOT NULL
              AND t.DueDate < SYSUTCDATETIME()
              AND t.StatusCode <> N'Completed' THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsOverdue
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
LEFT JOIN dbo.WorkflowAssignments a ON a.WorkflowTaskId = t.WorkflowTaskId AND a.IsActive = 1
LEFT JOIN dbo.Users u ON u.UserId = a.AssignedToUserId
ORDER BY
    CASE WHEN t.StatusCode = N'Completed' THEN 1 ELSE 0 END,
    CASE WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() THEN 0 ELSE 1 END,
    t.DueDate ASC,
    t.CreatedDate DESC;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new WorkQueueItem
                        {
                            Id = reader.GetInt32(0),
                            TaskCode = reader.GetString(1),
                            TaskName = reader.GetString(2),
                            Status = reader.GetString(3),
                            Priority = reader.GetString(4),
                            DueDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                            CreatedDate = reader.GetDateTime(6),
                            EntityType = reader.IsDBNull(7) ? null : reader.GetString(7),
                            EntityId = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                            AssignedTo = reader.IsDBNull(9) ? null : reader.GetString(9),
                            IsOverdue = !reader.IsDBNull(10) && reader.GetBoolean(10)
                        });
                    }
                }
            }
            catch
            {
                // LocalDB / schema may be unavailable during discovery demos
            }

            if (items.Count == 0)
            {
                items = BuildDemoWorkQueue();
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                items = items.Where(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                items = items.Where(x =>
                    (x.TaskCode != null && x.TaskCode.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.TaskName != null && x.TaskName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.EntityType != null && x.EntityType.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.AssignedTo != null && x.AssignedTo.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (x.Status != null && x.Status.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();
            }

            return items;
        }

        private static List<WorkQueueItem> BuildDemoWorkQueue()
        {
            var now = DateTime.UtcNow;
            return new List<WorkQueueItem>
            {
                new WorkQueueItem { Id = 1, TaskCode = "TASK-DEMO-0001", TaskName = "Review submission clearance", Status = "Pending", Priority = "High", DueDate = now.AddHours(-2), CreatedDate = now.AddDays(-1), EntityType = "Submission", EntityId = 1001, AssignedTo = null, IsOverdue = true },
                new WorkQueueItem { Id = 2, TaskCode = "TASK-DEMO-0002", TaskName = "Approve referral", Status = "InProgress", Priority = "Normal", DueDate = now.AddHours(6), CreatedDate = now.AddHours(-8), EntityType = "Submission", EntityId = 1002, AssignedTo = "Mary Johnson", IsOverdue = false },
                new WorkQueueItem { Id = 3, TaskCode = "TASK-DEMO-0003", TaskName = "Update claim reserve", Status = "Assigned", Priority = "High", DueDate = now.AddHours(4), CreatedDate = now.AddHours(-12), EntityType = "Claim", EntityId = 2001, AssignedTo = "Mary Johnson", IsOverdue = false },
                new WorkQueueItem { Id = 4, TaskCode = "TASK-DEMO-0004", TaskName = "Broker appointment follow-up", Status = "Pending", Priority = "Low", DueDate = now.AddDays(1), CreatedDate = now.AddHours(-3), EntityType = "Policy", EntityId = 501, AssignedTo = null, IsOverdue = false },
                new WorkQueueItem { Id = 5, TaskCode = "TASK-DEMO-0005", TaskName = "SLA escalation check", Status = "Completed", Priority = "Normal", DueDate = now.AddHours(-6), CreatedDate = now.AddDays(-2), EntityType = "Claim", EntityId = 2002, AssignedTo = "Mary Johnson", IsOverdue = false }
            };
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

        private sealed class SubmissionQueueItem
        {
            public int Id { get; set; }
            public string SubmissionNumber { get; set; }
            public string CustomerName { get; set; }
            public string BrokerName { get; set; }
            public string ProductName { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime ReceivedDate { get; set; }
            public DateTime? EffectiveDate { get; set; }
        }

        private sealed class ClaimQueueItem
        {
            public int Id { get; set; }
            public string ClaimNumber { get; set; }
            public string CustomerName { get; set; }
            public string PolicyNumber { get; set; }
            public string ClaimType { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime ReportedDate { get; set; }
            public DateTime LossDate { get; set; }
            public decimal TotalIncurred { get; set; }
            public decimal TotalReserved { get; set; }
        }

        private sealed class BrokerQueueItem
        {
            public int Id { get; set; }
            public string BrokerCode { get; set; }
            public string BrokerName { get; set; }
            public string Status { get; set; }
            public string LicenseState { get; set; }
            public DateTime? AppointmentDate { get; set; }
            public int PolicyCount { get; set; }
            public decimal WrittenPremium { get; set; }
            public int RenewalDueCount { get; set; }
            public string Priority { get; set; }
        }

        private sealed class WorkQueueItem
        {
            public int Id { get; set; }
            public string TaskCode { get; set; }
            public string TaskName { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime? DueDate { get; set; }
            public DateTime CreatedDate { get; set; }
            public string EntityType { get; set; }
            public int EntityId { get; set; }
            public string AssignedTo { get; set; }
            public bool IsOverdue { get; set; }
        }
    }
}
