using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Http;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Unified Workbench Experience (UWE) browse APIs: record summary + related graph.
    /// </summary>
    [RoutePrefix("api/browse/workbench")]
    public class WorkbenchViewsController : ApiController
    {
        private static readonly string[] CustomerTabs =
        {
            "overview", "policies", "claims", "submissions", "invoices", "activity", "related"
        };

        private static readonly string[] PolicyTabs =
        {
            "overview", "claims", "activity", "related"
        };

        private static readonly string[] ClaimTabs =
        {
            "overview", "activity", "related"
        };

        private static readonly string[] SubmissionTabs =
        {
            "overview", "activity", "related"
        };

        [HttpGet]
        [Route("{type}/{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetRecord(string type, int id)
        {
            if (id <= 0) return BadRequest("Invalid entity id.");
            var entityType = NormalizeType(type);
            if (entityType == null) return BadRequest("Unsupported entity type.");

            try
            {
                using (var conn = OpenConnection())
                {
                    switch (entityType)
                    {
                        case "customer":
                            return GetCustomerRecord(conn, id);
                        case "policy":
                            return GetPolicyRecord(conn, id);
                        case "claim":
                            return GetClaimRecord(conn, id);
                        case "submission":
                            return GetSubmissionRecord(conn, id);
                        default:
                            return BadRequest("Unsupported entity type.");
                    }
                }
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpGet]
        [Route("{type}/{id:int}/related")]
        [AllowAnonymous]
        public IHttpActionResult GetRelated(string type, int id)
        {
            if (id <= 0) return BadRequest("Invalid entity id.");
            var entityType = NormalizeType(type);
            if (entityType == null) return BadRequest("Unsupported entity type.");

            try
            {
                using (var conn = OpenConnection())
                {
                    switch (entityType)
                    {
                        case "customer":
                            return Ok(new
                            {
                                entityType,
                                entityId = id,
                                groups = LoadCustomerRelated(conn, id),
                                generatedAtUtc = DateTime.UtcNow
                            });
                        case "policy":
                            return Ok(new
                            {
                                entityType,
                                entityId = id,
                                groups = LoadPolicyRelated(conn, id),
                                generatedAtUtc = DateTime.UtcNow
                            });
                        case "claim":
                            return Ok(new
                            {
                                entityType,
                                entityId = id,
                                groups = LoadClaimRelated(conn, id),
                                generatedAtUtc = DateTime.UtcNow
                            });
                        case "submission":
                            return Ok(new
                            {
                                entityType,
                                entityId = id,
                                groups = LoadSubmissionRelated(conn, id),
                                generatedAtUtc = DateTime.UtcNow
                            });
                        default:
                            return BadRequest("Unsupported entity type.");
                    }
                }
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpGet]
        [Route("{type}/{id:int}/activity")]
        [AllowAnonymous]
        public IHttpActionResult GetActivity(
            string type,
            int id,
            [FromUri] string category = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            if (id <= 0) return BadRequest("Invalid entity id.");
            var entityType = NormalizeType(type);
            if (entityType == null) return BadRequest("Unsupported entity type.");
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 50;

            try
            {
                using (var conn = OpenConnection())
                {
                    var all = LoadActivity(conn, entityType, id);
                    var cat = string.IsNullOrWhiteSpace(category) || string.Equals(category, "ALL", StringComparison.OrdinalIgnoreCase)
                        ? null
                        : category.Trim();

                    if (cat != null)
                    {
                        all = all.Where(e => string.Equals(e.Category, cat, StringComparison.OrdinalIgnoreCase)).ToList();
                    }

                    var total = all.Count;
                    var items = all
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(e => new
                        {
                            e.EventType,
                            e.Category,
                            e.Summary,
                            e.ActorName,
                            e.OccurredDate,
                            e.DeepLinkState,
                            e.DeepLinkParams
                        })
                        .ToList();

                    return Ok(new
                    {
                        entityType,
                        entityId = id,
                        category = cat ?? "ALL",
                        page,
                        pageSize,
                        total,
                        items,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        private IHttpActionResult GetCustomerRecord(SqlConnection conn, int id)
        {
            using (var cmd = new SqlCommand(@"
SELECT
    c.CustomerId, c.CustomerNumber, c.LegalName, c.DbaName, c.StatusCode, c.CustomerTypeCode,
    ISNULL(b.LegalName, N'—') AS BrokerName, c.PrimaryBrokerId,
    ISNULL(uw.DisplayName, N'Unassigned') AS UnderwriterName,
    c.IndustryCode, c.NaicsCode, c.AnnualRevenue, c.EmployeeCount,
    (SELECT COUNT(*) FROM dbo.Policies p WHERE p.CustomerId = c.CustomerId AND p.IsDeleted = 0) AS PolicyCount,
    (SELECT COUNT(*) FROM dbo.Claims cl
        INNER JOIN dbo.Policies p2 ON p2.PolicyId = cl.PolicyId
        WHERE p2.CustomerId = c.CustomerId AND cl.IsDeleted = 0) AS ClaimCount,
    (SELECT COUNT(*) FROM dbo.Submissions s WHERE s.CustomerId = c.CustomerId) AS SubmissionCount,
    (SELECT COUNT(*) FROM dbo.Invoices i WHERE i.CustomerId = c.CustomerId) AS InvoiceCount
FROM dbo.Customers c
LEFT JOIN dbo.Brokers b ON b.BrokerId = c.PrimaryBrokerId
LEFT JOIN dbo.Users uw ON uw.UserId = c.UnderwriterId
WHERE c.CustomerId = @id AND c.IsDeleted = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return NotFound();

                    var legalName = r.GetString(2);
                    var customerNumber = r.GetString(1);
                    var status = r.GetString(4);

                    return Ok(new
                    {
                        entityType = "customer",
                        entityId = r.GetInt32(0),
                        title = legalName,
                        subtitle = customerNumber,
                        status,
                        statusTone = StatusTone(status),
                        tabs = CustomerTabs,
                        breadcrumb = new object[]
                        {
                            new { label = "Home", sref = "app.dashboard.executive" },
                            new { label = "Customers", sref = "app.customers.list" },
                            new { label = legalName }
                        },
                        parent = (object)null,
                        summary = new
                        {
                            customerNumber,
                            legalName,
                            dbaName = r.IsDBNull(3) ? null : r.GetString(3),
                            status,
                            customerType = r.GetString(5),
                            brokerName = r.GetString(6),
                            primaryBrokerId = r.IsDBNull(7) ? (int?)null : r.GetInt32(7),
                            underwriterName = r.GetString(8),
                            industryCode = r.IsDBNull(9) ? null : r.GetString(9),
                            naicsCode = r.IsDBNull(10) ? null : r.GetString(10),
                            annualRevenue = r.IsDBNull(11) ? (decimal?)null : r.GetDecimal(11),
                            employeeCount = r.IsDBNull(12) ? (int?)null : r.GetInt32(12),
                            policyCount = GetInt(r, 13),
                            claimCount = GetInt(r, 14),
                            submissionCount = GetInt(r, 15),
                            invoiceCount = GetInt(r, 16)
                        },
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        private IHttpActionResult GetPolicyRecord(SqlConnection conn, int id)
        {
            using (var cmd = new SqlCommand(@"
SELECT
    p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.ExpirationDate,
    p.WrittenPremium, p.AnnualPremium, p.CurrencyCode,
    c.CustomerId, c.LegalName AS CustomerName, c.CustomerNumber,
    pr.ProductName, pr.LineOfBusinessCode,
    ISNULL(b.LegalName, N'—') AS BrokerName,
    (SELECT COUNT(*) FROM dbo.Claims cl WHERE cl.PolicyId = p.PolicyId AND cl.IsDeleted = 0) AS ClaimCount
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
INNER JOIN dbo.Products pr ON pr.ProductId = p.ProductId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.PolicyId = @id AND p.IsDeleted = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return NotFound();

                    var policyNumber = r.GetString(1);
                    var status = r.GetString(2);
                    var customerId = r.GetInt32(8);
                    var customerName = r.GetString(9);

                    return Ok(new
                    {
                        entityType = "policy",
                        entityId = r.GetInt32(0),
                        title = policyNumber,
                        subtitle = customerName,
                        status,
                        statusTone = StatusTone(status),
                        tabs = PolicyTabs,
                        breadcrumb = new object[]
                        {
                            new { label = "Home", sref = "app.dashboard.executive" },
                            new { label = "Policies", sref = "app.policies.list" },
                            new { label = customerName, sref = "app.workbench.record", srefParams = new { type = "customer", id = customerId, tab = "overview" } },
                            new { label = policyNumber }
                        },
                        parent = new { entityType = "customer", entityId = customerId, title = customerName },
                        summary = new
                        {
                            policyNumber,
                            status,
                            effectiveDate = r.GetDateTime(3),
                            expirationDate = r.GetDateTime(4),
                            writtenPremium = r.GetDecimal(5),
                            annualPremium = r.GetDecimal(6),
                            currencyCode = r.GetString(7),
                            customerId,
                            customerName,
                            customerNumber = r.GetString(10),
                            productName = r.GetString(11),
                            lineOfBusiness = r.GetString(12),
                            brokerName = r.GetString(13),
                            claimCount = GetInt(r, 14)
                        },
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        private IHttpActionResult GetClaimRecord(SqlConnection conn, int id)
        {
            using (var cmd = new SqlCommand(@"
SELECT
    cl.ClaimId, cl.ClaimNumber, cl.ClaimStatusCode, cl.ClaimTypeCode,
    cl.LossDate, cl.ReportedDate, cl.TotalIncurred, cl.TotalPaid, cl.TotalReserved,
    c.CustomerId, c.LegalName AS CustomerName, c.CustomerNumber,
    p.PolicyId, p.PolicyNumber,
    ISNULL(adj.DisplayName, N'Unassigned') AS AdjusterName
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
LEFT JOIN dbo.Users adj ON adj.UserId = cl.AdjusterId
WHERE cl.ClaimId = @id AND cl.IsDeleted = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return NotFound();

                    var claimNumber = r.GetString(1);
                    var status = r.GetString(2);
                    var customerId = r.GetInt32(9);
                    var customerName = r.GetString(10);
                    var policyId = r.GetInt32(12);
                    var policyNumber = r.GetString(13);

                    return Ok(new
                    {
                        entityType = "claim",
                        entityId = r.GetInt32(0),
                        title = claimNumber,
                        subtitle = customerName,
                        status,
                        statusTone = StatusTone(status),
                        tabs = ClaimTabs,
                        breadcrumb = new object[]
                        {
                            new { label = "Home", sref = "app.dashboard.executive" },
                            new { label = "Claims", sref = "app.claims.list" },
                            new { label = policyNumber, sref = "app.workbench.record", srefParams = new { type = "policy", id = policyId, tab = "overview" } },
                            new { label = claimNumber }
                        },
                        parent = new { entityType = "policy", entityId = policyId, title = policyNumber },
                        summary = new
                        {
                            claimNumber,
                            status,
                            claimType = r.GetString(3),
                            lossDate = r.GetDateTime(4),
                            reportedDate = r.GetDateTime(5),
                            totalIncurred = r.GetDecimal(6),
                            totalPaid = r.GetDecimal(7),
                            totalReserved = r.GetDecimal(8),
                            customerId,
                            customerName,
                            customerNumber = r.GetString(11),
                            policyId,
                            policyNumber,
                            adjusterName = r.GetString(14)
                        },
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        private IHttpActionResult GetSubmissionRecord(SqlConnection conn, int id)
        {
            using (var cmd = new SqlCommand(@"
SELECT
    s.SubmissionId, s.SubmissionNumber, s.StatusCode, s.ReceivedDate, s.TargetEffectiveDate,
    c.CustomerId, c.LegalName AS CustomerName, c.CustomerNumber,
    ISNULL(b.LegalName, N'—') AS BrokerName,
    pr.ProductName, pr.ProductCode,
    ISNULL(u.DisplayName, N'Unassigned') AS UnderwriterName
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

                    var submissionNumber = r.GetString(1);
                    var status = r.GetString(2);
                    var customerId = r.GetInt32(5);
                    var customerName = r.GetString(6);

                    return Ok(new
                    {
                        entityType = "submission",
                        entityId = r.GetInt32(0),
                        title = submissionNumber,
                        subtitle = customerName,
                        status,
                        statusTone = StatusTone(status),
                        tabs = SubmissionTabs,
                        breadcrumb = new object[]
                        {
                            new { label = "Home", sref = "app.dashboard.executive" },
                            new { label = "Underwriting", sref = "app.underwriting.queue" },
                            new { label = customerName, sref = "app.workbench.record", srefParams = new { type = "customer", id = customerId, tab = "overview" } },
                            new { label = submissionNumber }
                        },
                        parent = new { entityType = "customer", entityId = customerId, title = customerName },
                        summary = new
                        {
                            submissionNumber,
                            status,
                            receivedDate = r.GetDateTime(3),
                            targetEffectiveDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                            customerId,
                            customerName,
                            customerNumber = r.GetString(7),
                            brokerName = r.GetString(8),
                            productName = r.GetString(9),
                            productCode = r.GetString(10),
                            underwriterName = r.GetString(11)
                        },
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        private static List<object> LoadCustomerRelated(SqlConnection conn, int customerId)
        {
            var groups = new List<object>();

            var policies = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.WrittenPremium, pr.ProductName
FROM dbo.Policies p
INNER JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.CustomerId = @id AND p.IsDeleted = 0
ORDER BY p.EffectiveDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", customerId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        policies.Add(RelatedItem(
                            "policy", r.GetInt32(0), r.GetString(1), r.GetString(2),
                            r.GetString(5) + " · Eff " + r.GetDateTime(3).ToString("yyyy-MM-dd")));
                    }
                }
            }
            groups.Add(Group("policies", "Policies", policies));

            var claims = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 cl.ClaimId, cl.ClaimNumber, cl.ClaimStatusCode, cl.LossDate, p.PolicyNumber
FROM dbo.Claims cl
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
WHERE p.CustomerId = @id AND cl.IsDeleted = 0
ORDER BY cl.ReportedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", customerId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        claims.Add(RelatedItem(
                            "claim", r.GetInt32(0), r.GetString(1), r.GetString(2),
                            r.GetString(4) + " · Loss " + r.GetDateTime(3).ToString("yyyy-MM-dd")));
                    }
                }
            }
            groups.Add(Group("claims", "Claims", claims));

            var submissions = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 s.SubmissionId, s.SubmissionNumber, s.StatusCode, s.ReceivedDate, pr.ProductName
FROM dbo.Submissions s
INNER JOIN dbo.Products pr ON pr.ProductId = s.ProductId
WHERE s.CustomerId = @id
ORDER BY s.ReceivedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", customerId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        submissions.Add(RelatedItem(
                            "submission", r.GetInt32(0), r.GetString(1), r.GetString(2),
                            r.GetString(4) + " · " + r.GetDateTime(3).ToString("yyyy-MM-dd")));
                    }
                }
            }
            groups.Add(Group("submissions", "Submissions", submissions));

            var invoices = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, (i.TotalAmount - i.AmountPaid) AS BalanceDue
FROM dbo.Invoices i
WHERE i.CustomerId = @id
ORDER BY i.InvoiceDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", customerId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        invoices.Add(new
                        {
                            entityType = "invoice",
                            entityId = r.GetInt32(0),
                            title = r.GetString(1),
                            status = r.GetString(2),
                            meta = "Balance " + r.GetDecimal(4).ToString("C") + " · " + r.GetDateTime(3).ToString("yyyy-MM-dd"),
                            sref = "app.billing.invoiceDetail",
                            srefParams = new { invoiceId = r.GetInt32(0) }
                        });
                    }
                }
            }
            groups.Add(Group("invoices", "Invoices", invoices));

            var documents = LoadDocuments(conn, "Customer", customerId);
            if (documents.Count > 0)
            {
                groups.Add(Group("documents", "Documents", documents));
            }

            return groups;
        }

        private static List<object> LoadPolicyRelated(SqlConnection conn, int policyId)
        {
            var groups = new List<object>();

            using (var cmd = new SqlCommand(@"
SELECT c.CustomerId, c.LegalName, c.CustomerNumber, c.StatusCode
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
WHERE p.PolicyId = @id AND p.IsDeleted = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", policyId);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        groups.Add(Group("customer", "Customer", new List<object>
                        {
                            RelatedItem("customer", r.GetInt32(0), r.GetString(1), r.GetString(3), r.GetString(2))
                        }));
                    }
                }
            }

            var claims = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 ClaimId, ClaimNumber, ClaimStatusCode, LossDate
FROM dbo.Claims
WHERE PolicyId = @id AND IsDeleted = 0
ORDER BY ReportedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", policyId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        claims.Add(RelatedItem(
                            "claim", r.GetInt32(0), r.GetString(1), r.GetString(2),
                            "Loss " + r.GetDateTime(3).ToString("yyyy-MM-dd")));
                    }
                }
            }
            groups.Add(Group("claims", "Claims", claims));

            var invoices = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 i.InvoiceId, i.InvoiceNumber, i.StatusCode, i.InvoiceDate, (i.TotalAmount - i.AmountPaid) AS BalanceDue
FROM dbo.Invoices i
WHERE i.PolicyId = @id
ORDER BY i.InvoiceDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", policyId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        invoices.Add(new
                        {
                            entityType = "invoice",
                            entityId = r.GetInt32(0),
                            title = r.GetString(1),
                            status = r.GetString(2),
                            meta = "Balance " + r.GetDecimal(4).ToString("C") + " · " + r.GetDateTime(3).ToString("yyyy-MM-dd"),
                            sref = "app.billing.invoiceDetail",
                            srefParams = new { invoiceId = r.GetInt32(0) }
                        });
                    }
                }
            }
            groups.Add(Group("invoices", "Invoices", invoices));

            var documents = LoadDocuments(conn, "Policy", policyId);
            if (documents.Count > 0)
            {
                groups.Add(Group("documents", "Documents", documents));
            }

            return groups;
        }

        private static List<object> LoadClaimRelated(SqlConnection conn, int claimId)
        {
            var groups = new List<object>();

            using (var cmd = new SqlCommand(@"
SELECT
    c.CustomerId, c.LegalName, c.StatusCode, c.CustomerNumber,
    p.PolicyId, p.PolicyNumber, p.StatusCode
FROM dbo.Claims cl
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
WHERE cl.ClaimId = @id AND cl.IsDeleted = 0;", conn))
            {
                cmd.Parameters.AddWithValue("@id", claimId);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        groups.Add(Group("customer", "Customer", new List<object>
                        {
                            RelatedItem("customer", r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3))
                        }));
                        groups.Add(Group("policy", "Policy", new List<object>
                        {
                            RelatedItem("policy", r.GetInt32(4), r.GetString(5), r.GetString(6), null)
                        }));
                    }
                }
            }

            var documents = LoadDocuments(conn, "Claim", claimId);
            if (documents.Count > 0)
            {
                groups.Add(Group("documents", "Documents", documents));
            }

            return groups;
        }

        private static List<object> LoadSubmissionRelated(SqlConnection conn, int submissionId)
        {
            var groups = new List<object>();

            using (var cmd = new SqlCommand(@"
SELECT c.CustomerId, c.LegalName, c.StatusCode, c.CustomerNumber,
       ISNULL(b.BrokerId, 0), ISNULL(b.LegalName, N'—'), ISNULL(b.BrokerCode, N'—')
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
WHERE s.SubmissionId = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", submissionId);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        groups.Add(Group("customer", "Customer", new List<object>
                        {
                            RelatedItem("customer", r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3))
                        }));
                        var brokerId = r.GetInt32(4);
                        if (brokerId > 0)
                        {
                            groups.Add(Group("broker", "Broker", new List<object>
                            {
                                new
                                {
                                    entityType = "broker",
                                    entityId = brokerId,
                                    title = r.GetString(5),
                                    status = (string)null,
                                    meta = r.GetString(6),
                                    sref = "app.brokers.detail",
                                    srefParams = new { brokerId }
                                }
                            }));
                        }
                    }
                }
            }

            var quotes = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 25 q.QuoteId, q.QuoteNumber, q.StatusCode, q.QuotedPremium, q.EffectiveDate
FROM dbo.Quotes q
WHERE q.CustomerId = (SELECT CustomerId FROM dbo.Submissions WHERE SubmissionId = @id)
  AND q.ProductId = (SELECT ProductId FROM dbo.Submissions WHERE SubmissionId = @id)
ORDER BY q.CreatedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@id", submissionId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        quotes.Add(new
                        {
                            entityType = "quote",
                            entityId = r.GetInt32(0),
                            title = r.GetString(1),
                            status = r.GetString(2),
                            meta = r.GetDecimal(3).ToString("C") + " · Eff " +
                                   (r.IsDBNull(4) ? "—" : r.GetDateTime(4).ToString("yyyy-MM-dd")),
                            sref = "app.underwriting.submission",
                            srefParams = new { submissionId }
                        });
                    }
                }
            }
            groups.Add(Group("quotes", "Quotes", quotes));

            var documents = LoadDocuments(conn, "Submission", submissionId);
            if (documents.Count > 0)
            {
                groups.Add(Group("documents", "Documents", documents));
            }

            return groups;
        }

        private static List<object> LoadDocuments(SqlConnection conn, string entityType, int entityId)
        {
            var items = new List<object>();
            using (var cmd = new SqlCommand(@"
SELECT TOP 15 d.DocumentId, d.Title, d.StatusCode, d.DocumentTypeCode, d.CreatedDate
FROM dbo.DocumentLinks dl
INNER JOIN dbo.Documents d ON d.DocumentId = dl.DocumentId
WHERE dl.EntityType = @etype AND dl.EntityId = @eid AND d.IsDeleted = 0
ORDER BY d.CreatedDate DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@etype", entityType);
                cmd.Parameters.AddWithValue("@eid", entityId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(new
                        {
                            entityType = "document",
                            entityId = r.GetInt32(0),
                            title = r.GetString(1),
                            status = r.IsDBNull(2) ? null : r.GetString(2),
                            meta = (r.IsDBNull(3) ? "" : r.GetString(3) + " · ") +
                                   (r.IsDBNull(4) ? "" : r.GetDateTime(4).ToString("yyyy-MM-dd")),
                            sref = "app.documents.viewer",
                            srefParams = new { documentId = r.GetInt32(0) }
                        });
                    }
                }
            }
            return items;
        }

        private sealed class ActivityEvent
        {
            public string EventType { get; set; }
            public string Category { get; set; }
            public string Summary { get; set; }
            public string ActorName { get; set; }
            public DateTime OccurredDate { get; set; }
            public string DeepLinkState { get; set; }
            public object DeepLinkParams { get; set; }
        }

        private static List<ActivityEvent> LoadActivity(SqlConnection conn, string entityType, int id)
        {
            switch (entityType)
            {
                case "customer":
                    return LoadCustomerActivity(conn, id);
                case "policy":
                    return LoadPolicyActivity(conn, id);
                case "claim":
                    return LoadClaimActivity(conn, id);
                case "submission":
                    return LoadSubmissionActivity(conn, id);
                default:
                    return new List<ActivityEvent>();
            }
        }

        private static List<ActivityEvent> LoadCustomerActivity(SqlConnection conn, int customerId)
        {
            var events = new List<ActivityEvent>();

            AppendActivity(conn, events, @"
SELECT TOP 40 N'note', N'Status',
       LEFT(N'Note: ' + REPLACE(REPLACE(n.NoteText, CHAR(13), N' '), CHAR(10), N' '), 220),
       ISNULL(u.DisplayName, N'System'), n.CreatedDate
FROM dbo.CustomerNotes n
LEFT JOIN dbo.Users u ON u.UserId = n.CreatedBy
WHERE n.CustomerId = @id
ORDER BY n.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'policy', N'Status',
       N'Policy ' + p.PolicyNumber + N' · ' + p.StatusCode,
       ISNULL(u.DisplayName, N'System'), p.CreatedDate
FROM dbo.Policies p
LEFT JOIN dbo.Users u ON u.UserId = p.CreatedBy
WHERE p.CustomerId = @id AND p.IsDeleted = 0
ORDER BY p.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'claim', N'Status',
       N'Claim ' + cl.ClaimNumber + N' · ' + cl.ClaimStatusCode,
       ISNULL(u.DisplayName, N'System'), cl.CreatedDate
FROM dbo.Claims cl
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
LEFT JOIN dbo.Users u ON u.UserId = cl.CreatedBy
WHERE p.CustomerId = @id AND cl.IsDeleted = 0
ORDER BY cl.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'invoice', N'Financial',
       N'Invoice ' + i.InvoiceNumber + N' · ' + i.StatusCode + N' · ' + FORMAT(i.TotalAmount, 'C'),
       ISNULL(u.DisplayName, N'System'), i.CreatedDate
FROM dbo.Invoices i
LEFT JOIN dbo.Users u ON u.UserId = i.CreatedBy
WHERE i.CustomerId = @id
ORDER BY i.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'payment', N'Financial',
       N'Payment ' + p.PaymentNumber + N' · ' + FORMAT(p.PaymentAmount, 'C') + N' · ' + p.StatusCode,
       ISNULL(u.DisplayName, N'System'), p.CreatedDate
FROM dbo.Payments p
LEFT JOIN dbo.Users u ON u.UserId = p.CreatedBy
WHERE p.CustomerId = @id
ORDER BY p.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 20 N'document', N'Documents',
       N'Document: ' + d.Title + N' · ' + d.StatusCode,
       ISNULL(u.DisplayName, N'System'), d.CreatedDate
FROM dbo.DocumentLinks dl
INNER JOIN dbo.Documents d ON d.DocumentId = dl.DocumentId
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE dl.EntityType = N'Customer' AND dl.EntityId = @id AND d.IsDeleted = 0
ORDER BY d.CreatedDate DESC;", customerId);

            AppendActivity(conn, events, @"
SELECT TOP 15 N'workflow', N'Workflow',
       N'Workflow ' + wi.StatusCode + N' · ' + ISNULL(wd.WorkflowName, wi.EntityType),
       ISNULL(u.DisplayName, N'System'), wi.StartedDate
FROM dbo.WorkflowInstances wi
LEFT JOIN dbo.WorkflowDefinitions wd ON wd.WorkflowDefinitionId = wi.WorkflowDefinitionId
LEFT JOIN dbo.Users u ON u.UserId = wi.StartedBy
WHERE wi.EntityType IN (N'Customer', N'customer') AND wi.EntityId = @id
ORDER BY wi.StartedDate DESC;", customerId);

            return events.OrderByDescending(e => e.OccurredDate).ToList();
        }

        private static List<ActivityEvent> LoadPolicyActivity(SqlConnection conn, int policyId)
        {
            var events = new List<ActivityEvent>();

            AppendActivity(conn, events, @"
SELECT TOP 30 N'version', N'Status',
       N'Version ' + CAST(v.VersionNumber AS NVARCHAR(10)) + N' · ' + v.VersionTypeCode +
       CASE WHEN LEN(ISNULL(v.ChangeDescription, N'')) > 0 THEN N' — ' + LEFT(v.ChangeDescription, 120) ELSE N'' END,
       N'System', v.CreatedDate
FROM dbo.PolicyVersions v
WHERE v.PolicyId = @id
ORDER BY v.CreatedDate DESC;", policyId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'claim', N'Status',
       N'Claim ' + cl.ClaimNumber + N' · ' + cl.ClaimStatusCode,
       ISNULL(u.DisplayName, N'System'), cl.CreatedDate
FROM dbo.Claims cl
LEFT JOIN dbo.Users u ON u.UserId = cl.CreatedBy
WHERE cl.PolicyId = @id AND cl.IsDeleted = 0
ORDER BY cl.CreatedDate DESC;", policyId);

            AppendActivity(conn, events, @"
SELECT TOP 20 N'invoice', N'Financial',
       N'Invoice ' + i.InvoiceNumber + N' · ' + i.StatusCode,
       ISNULL(u.DisplayName, N'System'), i.CreatedDate
FROM dbo.Invoices i
LEFT JOIN dbo.Users u ON u.UserId = i.CreatedBy
WHERE i.PolicyId = @id
ORDER BY i.CreatedDate DESC;", policyId);

            AppendActivity(conn, events, @"
SELECT TOP 15 N'document', N'Documents',
       N'Document: ' + d.Title,
       ISNULL(u.DisplayName, N'System'), d.CreatedDate
FROM dbo.DocumentLinks dl
INNER JOIN dbo.Documents d ON d.DocumentId = dl.DocumentId
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE dl.EntityType = N'Policy' AND dl.EntityId = @id AND d.IsDeleted = 0
ORDER BY d.CreatedDate DESC;", policyId);

            return events.OrderByDescending(e => e.OccurredDate).ToList();
        }

        private static List<ActivityEvent> LoadClaimActivity(SqlConnection conn, int claimId)
        {
            var events = new List<ActivityEvent>();

            AppendActivity(conn, events, @"
SELECT TOP 40 N'event', N'Status',
       ISNULL(e.EventTypeCode, N'Event') + N': ' + LEFT(ISNULL(e.EventDescription, N''), 180),
       ISNULL(u.DisplayName, N'System'), e.EventDate
FROM dbo.ClaimEvents e
LEFT JOIN dbo.Users u ON u.UserId = e.CreatedBy
WHERE e.ClaimId = @id
ORDER BY e.EventDate DESC;", claimId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'reserve', N'Financial',
       N'Reserve ' + r.ReserveTypeCode + N' · ' + FORMAT(r.ReserveAmount, 'C'),
       ISNULL(u.DisplayName, N'System'), r.CreatedDate
FROM dbo.ClaimReserves r
LEFT JOIN dbo.Users u ON u.UserId = r.CreatedBy
WHERE r.ClaimId = @id
ORDER BY r.CreatedDate DESC;", claimId);

            AppendActivity(conn, events, @"
SELECT TOP 25 N'payment', N'Financial',
       N'Claim payment to ' + ISNULL(p.PayeeName, N'—') + N' · ' + FORMAT(p.PaymentAmount, 'C'),
       ISNULL(u.DisplayName, N'System'), p.CreatedDate
FROM dbo.ClaimPayments p
LEFT JOIN dbo.Users u ON u.UserId = p.CreatedBy
WHERE p.ClaimId = @id
ORDER BY p.CreatedDate DESC;", claimId);

            AppendActivity(conn, events, @"
SELECT TOP 15 N'document', N'Documents',
       N'Document: ' + d.Title,
       ISNULL(u.DisplayName, N'System'), d.CreatedDate
FROM dbo.DocumentLinks dl
INNER JOIN dbo.Documents d ON d.DocumentId = dl.DocumentId
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE dl.EntityType = N'Claim' AND dl.EntityId = @id AND d.IsDeleted = 0
ORDER BY d.CreatedDate DESC;", claimId);

            AppendActivity(conn, events, @"
SELECT TOP 15 N'workflow', N'Workflow',
       N'Workflow ' + wi.StatusCode,
       ISNULL(u.DisplayName, N'System'), wi.StartedDate
FROM dbo.WorkflowInstances wi
LEFT JOIN dbo.Users u ON u.UserId = wi.StartedBy
WHERE wi.EntityType IN (N'Claim', N'claim') AND wi.EntityId = @id
ORDER BY wi.StartedDate DESC;", claimId);

            return events.OrderByDescending(e => e.OccurredDate).ToList();
        }

        private static List<ActivityEvent> LoadSubmissionActivity(SqlConnection conn, int submissionId)
        {
            var events = new List<ActivityEvent>();

            AppendActivity(conn, events, @"
SELECT TOP 20 N'assessment', N'Status',
       N'Assessment ' + ISNULL(a.AssessmentTypeCode, N'') + N' · score ' + ISNULL(CAST(a.Score AS NVARCHAR(20)), N'—'),
       ISNULL(u.DisplayName, N'System'), a.AssessmentDate
FROM dbo.RiskAssessments a
INNER JOIN dbo.Risks rk ON rk.RiskId = a.RiskId
LEFT JOIN dbo.Users u ON u.UserId = a.AssessedBy
WHERE rk.SubmissionId = @id
ORDER BY a.AssessmentDate DESC;", submissionId);

            AppendActivity(conn, events, @"
SELECT TOP 20 N'referral', N'Workflow',
       N'Referral ' + ISNULL(r.StatusCode, N'') + N' · ' + ISNULL(r.ReferralReasonCode, N'') +
       CASE WHEN LEN(ISNULL(r.ReferralNotes, N'')) > 0 THEN N' — ' + LEFT(r.ReferralNotes, 120) ELSE N'' END,
       N'System', r.CreatedDate
FROM dbo.UnderwritingReferrals r
WHERE r.SubmissionId = @id
ORDER BY r.CreatedDate DESC;", submissionId);

            AppendActivity(conn, events, @"
SELECT TOP 20 N'risk', N'Status',
       N'Risk ' + ISNULL(rk.RiskTypeCode, N'') + N': ' + LEFT(ISNULL(rk.RiskDescription, N''), 140),
       N'System', rk.CreatedDate
FROM dbo.Risks rk
WHERE rk.SubmissionId = @id
ORDER BY rk.CreatedDate DESC;", submissionId);

            AppendActivity(conn, events, @"
SELECT TOP 20 N'quote', N'Financial',
       N'Quote ' + q.QuoteNumber + N' · ' + q.StatusCode + N' · ' + FORMAT(ISNULL(q.QuotedPremium, 0), 'C'),
       ISNULL(u.DisplayName, N'System'), q.CreatedDate
FROM dbo.Quotes q
LEFT JOIN dbo.Users u ON u.UserId = q.CreatedBy
WHERE q.CustomerId = (SELECT CustomerId FROM dbo.Submissions WHERE SubmissionId = @id)
  AND q.ProductId = (SELECT ProductId FROM dbo.Submissions WHERE SubmissionId = @id)
ORDER BY q.CreatedDate DESC;", submissionId);

            AppendActivity(conn, events, @"
SELECT TOP 15 N'document', N'Documents',
       N'Document: ' + d.Title,
       ISNULL(u.DisplayName, N'System'), d.CreatedDate
FROM dbo.DocumentLinks dl
INNER JOIN dbo.Documents d ON d.DocumentId = dl.DocumentId
LEFT JOIN dbo.Users u ON u.UserId = d.CreatedBy
WHERE dl.EntityType = N'Submission' AND dl.EntityId = @id AND d.IsDeleted = 0
ORDER BY d.CreatedDate DESC;", submissionId);

            return events.OrderByDescending(e => e.OccurredDate).ToList();
        }

        private static void AppendActivity(SqlConnection conn, List<ActivityEvent> target, string sql, int id)
        {
            try
            {
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            target.Add(new ActivityEvent
                            {
                                EventType = r.IsDBNull(0) ? "event" : r.GetString(0),
                                Category = r.IsDBNull(1) ? "Status" : r.GetString(1),
                                Summary = r.IsDBNull(2) ? "" : r.GetString(2),
                                ActorName = r.IsDBNull(3) ? "System" : r.GetString(3),
                                OccurredDate = r.IsDBNull(4) ? DateTime.UtcNow : r.GetDateTime(4)
                            });
                        }
                    }
                }
            }
            catch
            {
                // Federated sources may differ by environment; skip failing branches.
            }
        }

        private static object Group(string key, string label, List<object> items)
        {
            return new
            {
                key,
                label,
                count = items.Count,
                items
            };
        }

        private static object RelatedItem(string entityType, int entityId, string title, string status, string meta)
        {
            return new
            {
                entityType,
                entityId,
                title,
                status,
                meta,
                sref = "app.workbench.record",
                srefParams = new { type = entityType, id = entityId, tab = "overview" }
            };
        }

        private static string NormalizeType(string type)
        {
            var normalized = WorkbenchEntityTypes.Normalize(type);
            return WorkbenchEntityTypes.IsSupportedWorkbenchType(normalized) ? normalized : null;
        }

        private static string StatusTone(string status)
        {
            return WorkbenchEntityTypes.StatusTone(status);
        }

        private static int GetInt(SqlDataReader r, int i)
        {
            return r.IsDBNull(i) ? 0 : Convert.ToInt32(r.GetValue(i));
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
