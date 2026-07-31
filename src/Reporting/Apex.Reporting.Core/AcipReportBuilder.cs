using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace Apex.Reporting.Core
{
    /// <summary>
    /// Builds rich report payloads from live ACIP LocalDB tables.
    /// </summary>
    public static class AcipReportBuilder
    {
        public static object Build(string reportCode, out string summary)
        {
            switch ((reportCode ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "POLICY_PORTFOLIO":
                    return BuildPolicyPortfolio(out summary);
                case "CLAIMS_OPEN_RESERVES":
                    return BuildClaimsOpen(out summary);
                case "UW_SUBMISSION_QUEUE":
                    return BuildUwQueue(out summary);
                case "BROKER_PRODUCTION":
                    return BuildBrokerProduction(out summary);
                case "AR_AGING_SUMMARY":
                    return BuildArAging(out summary);
                case "CYBER_MGA_BORDEREAUX":
                    return BuildCyberBordereaux(out summary);
                case "WORKFLOW_SLA_BREACHES":
                    return BuildWorkflowSla(out summary);
                case "DOCUMENT_OCR_STATUS":
                    return BuildOcrStatus(out summary);
                default:
                    throw new InvalidOperationException("Unknown report code: " + reportCode);
            }
        }

        private static object BuildPolicyPortfolio(out string summary)
        {
            var byProduct = new List<object>();
            var byBroker = new List<object>();
            var sample = new List<object>();
            int policyCount = 0;
            decimal written = 0m;

            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT COUNT(*), ISNULL(SUM(WrittenPremium), 0)
FROM dbo.Policies
WHERE IsDeleted = 0 AND StatusCode IN (N'Active', N'Bound', N'Pending');", conn))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        policyCount = r.GetInt32(0);
                        written = r.GetDecimal(1);
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 12 ISNULL(pr.ProductCode, N'UNK'), ISNULL(pr.ProductName, N'Unknown'),
       COUNT(*), ISNULL(SUM(p.WrittenPremium), 0)
FROM dbo.Policies p
LEFT JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.IsDeleted = 0 AND p.StatusCode IN (N'Active', N'Bound', N'Pending')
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
                            policyCount = r.GetInt32(2),
                            writtenPremium = r.GetDecimal(3)
                        });
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 12 ISNULL(b.BrokerCode, N'UNASSIGNED'), ISNULL(b.LegalName, N'Unassigned'),
       COUNT(*), ISNULL(SUM(p.WrittenPremium), 0)
FROM dbo.Policies p
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.IsDeleted = 0 AND p.StatusCode IN (N'Active', N'Bound', N'Pending')
GROUP BY ISNULL(b.BrokerCode, N'UNASSIGNED'), ISNULL(b.LegalName, N'Unassigned')
ORDER BY SUM(p.WrittenPremium) DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        byBroker.Add(new
                        {
                            brokerCode = r.GetString(0),
                            brokerName = r.GetString(1), // Brokers.LegalName
                            policyCount = r.GetInt32(2),
                            writtenPremium = r.GetDecimal(3)
                        });
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 25 p.PolicyNumber, ISNULL(c.DBAName, c.LegalName), p.StatusCode,
       p.EffectiveDate, p.ExpirationDate, p.WrittenPremium, ISNULL(pr.ProductCode, N'')
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
LEFT JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.IsDeleted = 0
ORDER BY p.WrittenPremium DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        sample.Add(new
                        {
                            policyNumber = r.GetString(0),
                            insured = r.IsDBNull(1) ? null : r.GetString(1),
                            status = r.GetString(2),
                            effectiveDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3),
                            expiryDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                            writtenPremium = r.GetDecimal(5),
                            productCode = r.GetString(6)
                        });
                    }
                }
            }

            summary = string.Format("{0} in-force/pending policies · written premium {1:C}", policyCount, written);
            return new
            {
                reportCode = "POLICY_PORTFOLIO",
                title = "Policy Portfolio Summary",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.Policies",
                totals = new { policyCount, writtenPremium = written },
                byProduct,
                byBroker,
                topPolicies = sample
            };
        }

        private static object BuildClaimsOpen(out string summary)
        {
            var rows = new List<object>();
            int openCount = 0;
            decimal reserved = 0m, paid = 0m, incurred = 0m;

            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT COUNT(*), ISNULL(SUM(TotalReserved),0), ISNULL(SUM(TotalPaid),0), ISNULL(SUM(TotalIncurred),0)
FROM dbo.Claims
WHERE IsDeleted = 0 AND ClaimStatusCode NOT IN (N'Closed', N'Denied', N'Withdrawn');", conn))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        openCount = r.GetInt32(0);
                        reserved = r.GetDecimal(1);
                        paid = r.GetDecimal(2);
                        incurred = r.GetDecimal(3);
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 40 cl.ClaimNumber, p.PolicyNumber, ISNULL(c.DBAName, c.LegalName),
       cl.ClaimStatusCode, cl.ClaimTypeCode, cl.LossDate, cl.TotalReserved, cl.TotalPaid, cl.TotalIncurred
FROM dbo.Claims cl
INNER JOIN dbo.Policies p ON p.PolicyId = cl.PolicyId
INNER JOIN dbo.Customers c ON c.CustomerId = cl.CustomerId
WHERE cl.IsDeleted = 0 AND cl.ClaimStatusCode NOT IN (N'Closed', N'Denied', N'Withdrawn')
ORDER BY cl.TotalReserved DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        rows.Add(new
                        {
                            claimNumber = r.GetString(0),
                            policyNumber = r.GetString(1),
                            insured = r.IsDBNull(2) ? null : r.GetString(2),
                            status = r.GetString(3),
                            claimType = r.GetString(4),
                            lossDate = r.GetDateTime(5),
                            reserved = r.GetDecimal(6),
                            paid = r.GetDecimal(7),
                            incurred = r.GetDecimal(8)
                        });
                    }
                }
            }

            summary = string.Format("{0} open claims · reserves {1:C}", openCount, reserved);
            return new
            {
                reportCode = "CLAIMS_OPEN_RESERVES",
                title = "Open Claims & Reserves",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.Claims",
                totals = new { openCount, reserved, paid, incurred },
                claims = rows
            };
        }

        private static object BuildUwQueue(out string summary)
        {
            var byStatus = new List<object>();
            var queue = new List<object>();
            int total = 0;

            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*)
FROM dbo.Submissions
GROUP BY StatusCode
ORDER BY COUNT(*) DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var count = r.GetInt32(1);
                        total += count;
                        byStatus.Add(new { status = r.GetString(0), count });
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 40 s.SubmissionNumber, ISNULL(c.DBAName, c.LegalName), s.StatusCode,
       s.ReceivedDate, s.TargetEffectiveDate, ISNULL(pr.ProductCode, N''), ISNULL(b.BrokerCode, N'')
FROM dbo.Submissions s
INNER JOIN dbo.Customers c ON c.CustomerId = s.CustomerId
LEFT JOIN dbo.Products pr ON pr.ProductId = s.ProductId
LEFT JOIN dbo.Brokers b ON b.BrokerId = s.BrokerId
ORDER BY s.ReceivedDate DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        queue.Add(new
                        {
                            submissionNumber = r.GetString(0),
                            insured = r.IsDBNull(1) ? null : r.GetString(1),
                            status = r.GetString(2),
                            receivedDate = r.GetDateTime(3),
                            targetEffective = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                            productCode = r.GetString(5),
                            brokerCode = r.GetString(6)
                        });
                    }
                }
            }

            summary = string.Format("{0} submissions in UW pipeline", total);
            return new
            {
                reportCode = "UW_SUBMISSION_QUEUE",
                title = "Underwriting Submission Queue",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.Submissions",
                totals = new { submissionCount = total },
                byStatus,
                queue
            };
        }

        private static object BuildBrokerProduction(out string summary)
        {
            var rows = new List<object>();
            decimal totalPremium = 0m;

            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT TOP 30 ISNULL(b.BrokerCode, N'UNASSIGNED'), ISNULL(b.LegalName, N'Unassigned'),
       COUNT(*), ISNULL(SUM(p.WrittenPremium), 0)
FROM dbo.Policies p
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
WHERE p.IsDeleted = 0
GROUP BY ISNULL(b.BrokerCode, N'UNASSIGNED'), ISNULL(b.LegalName, N'Unassigned')
ORDER BY SUM(p.WrittenPremium) DESC;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var prem = r.GetDecimal(3);
                    totalPremium += prem;
                    rows.Add(new
                    {
                        brokerCode = r.GetString(0),
                        brokerName = r.GetString(1), // Brokers.LegalName
                        policyCount = r.GetInt32(2),
                        writtenPremium = prem
                    });
                }
            }

            summary = string.Format("{0} brokers · production {1:C}", rows.Count, totalPremium);
            return new
            {
                reportCode = "BROKER_PRODUCTION",
                title = "Broker Production",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.Policies + Brokers",
                totals = new { brokerCount = rows.Count, writtenPremium = totalPremium },
                brokers = rows
            };
        }

        private static object BuildArAging(out string summary)
        {
            var buckets = new List<object>();
            var invoices = new List<object>();
            decimal openBalance = 0m;

            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT
    CASE
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) <= 0 THEN N'Current'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 1 AND 30 THEN N'1-30'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 31 AND 60 THEN N'31-60'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 61 AND 90 THEN N'61-90'
        ELSE N'90+'
    END AS Bucket,
    COUNT(*),
    ISNULL(SUM(TotalAmount - AmountPaid), 0)
FROM dbo.Invoices
WHERE StatusCode NOT IN (N'Paid', N'Cancelled', N'Void')
GROUP BY
    CASE
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) <= 0 THEN N'Current'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 1 AND 30 THEN N'1-30'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 31 AND 60 THEN N'31-60'
        WHEN DATEDIFF(DAY, DueDate, SYSUTCDATETIME()) BETWEEN 61 AND 90 THEN N'61-90'
        ELSE N'90+'
    END;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var bal = r.GetDecimal(2);
                        openBalance += bal;
                        buckets.Add(new { bucket = r.GetString(0), invoiceCount = r.GetInt32(1), balance = bal });
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 40 i.InvoiceNumber, ISNULL(c.DBAName, c.LegalName), i.DueDate, i.StatusCode,
       i.TotalAmount, i.AmountPaid, (i.TotalAmount - i.AmountPaid)
FROM dbo.Invoices i
INNER JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
WHERE i.StatusCode NOT IN (N'Paid', N'Cancelled', N'Void')
ORDER BY (i.TotalAmount - i.AmountPaid) DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        invoices.Add(new
                        {
                            invoiceNumber = r.GetString(0),
                            customer = r.IsDBNull(1) ? null : r.GetString(1),
                            dueDate = r.GetDateTime(2),
                            status = r.GetString(3),
                            totalAmount = r.GetDecimal(4),
                            amountPaid = r.GetDecimal(5),
                            balanceDue = r.GetDecimal(6)
                        });
                    }
                }
            }

            summary = string.Format("Open AR {0:C} across aging buckets", openBalance);
            return new
            {
                reportCode = "AR_AGING_SUMMARY",
                title = "Accounts Receivable Aging",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.Invoices",
                totals = new { openBalance },
                buckets,
                invoices
            };
        }

        private static object BuildCyberBordereaux(out string summary)
        {
            var lines = new List<object>();
            decimal gross = 0m;

            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT TOP 40
    p.PolicyNumber,
    ISNULL(c.DBAName, c.LegalName),
    ISNULL(b.BrokerCode, N'BRK-NA'),
    ISNULL(pr.ProductCode, N'SPEC'),
    p.StatusCode,
    p.EffectiveDate,
    p.ExpirationDate,
    p.WrittenPremium,
    CAST(p.WrittenPremium * 0.20 AS DECIMAL(18,2)) AS Commission,
    CAST(p.WrittenPremium * 0.80 AS DECIMAL(18,2)) AS NetToCarrier
FROM dbo.Policies p
INNER JOIN dbo.Customers c ON c.CustomerId = p.CustomerId
LEFT JOIN dbo.Brokers b ON b.BrokerId = p.BrokerId
LEFT JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.IsDeleted = 0
ORDER BY p.WrittenPremium DESC;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    var g = r.GetDecimal(7);
                    gross += g;
                    lines.Add(new
                    {
                        externalPolicyId = r.GetString(0),
                        insuredName = r.IsDBNull(1) ? null : r.GetString(1),
                        brokerCode = r.GetString(2),
                        productCode = r.GetString(3),
                        transactionType = "InForceExtract",
                        status = r.GetString(4),
                        periodStart = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5),
                        periodEnd = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6),
                        grossPremium = g,
                        commission = r.GetDecimal(8),
                        netToCarrier = r.GetDecimal(9),
                        binderCode = "DA-CYBER-UK-2026",
                        currency = "USD"
                    });
                }
            }

            summary = string.Format("Bordereaux-style extract · {0} lines · gross {1:C}", lines.Count, gross);
            return new
            {
                reportCode = "CYBER_MGA_BORDEREAUX",
                title = "Cyber / Specialty Bordereaux Style",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance policies (specialty presentation)",
                binderCode = "DA-CYBER-UK-2026",
                period = DateTime.UtcNow.ToString("yyyy-MM"),
                totals = new
                {
                    lineCount = lines.Count,
                    grossPremium = gross,
                    commission = Math.Round(gross * 0.20m, 2),
                    netToCarrier = Math.Round(gross * 0.80m, 2)
                },
                lines
            };
        }

        private static object BuildWorkflowSla(out string summary)
        {
            var rows = new List<object>();
            if (!TableExists("WorkflowTasks"))
            {
                summary = "WorkflowTasks table not present";
                return new
                {
                    reportCode = "WORKFLOW_SLA_BREACHES",
                    title = "Workflow SLA Monitor",
                    generatedAtUtc = DateTime.UtcNow,
                    warning = "dbo.WorkflowTasks not found in this database.",
                    tasks = rows
                };
            }

            int open = 0, breached = 0;
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT TOP 50 t.WorkflowTaskId, t.TaskName, t.StatusCode, t.PriorityCode, t.DueDate,
       i.EntityType, i.EntityId,
       CASE WHEN t.DueDate < SYSUTCDATETIME() AND t.StatusCode NOT IN (N'Completed', N'Cancelled') THEN 1 ELSE 0 END
FROM dbo.WorkflowTasks t
INNER JOIN dbo.WorkflowInstances i ON i.WorkflowInstanceId = t.WorkflowInstanceId
WHERE t.StatusCode NOT IN (N'Completed', N'Cancelled')
ORDER BY t.DueDate ASC;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    open++;
                    var isBreach = r.GetInt32(7) == 1;
                    if (isBreach) breached++;
                    rows.Add(new
                    {
                        taskId = r.GetInt32(0),
                        title = r.IsDBNull(1) ? null : r.GetString(1),
                        status = r.GetString(2),
                        priority = r.IsDBNull(3) ? null : r.GetString(3),
                        dueDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                        entityType = r.IsDBNull(5) ? null : r.GetString(5),
                        entityId = r.IsDBNull(6) ? (int?)null : r.GetInt32(6),
                        breached = isBreach
                    });
                }
            }

            summary = string.Format("{0} open tasks · {1} breached SLA", open, breached);
            return new
            {
                reportCode = "WORKFLOW_SLA_BREACHES",
                title = "Workflow SLA Monitor",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.WorkflowTasks",
                totals = new { open, breached },
                tasks = rows
            };
        }

        private static object BuildOcrStatus(out string summary)
        {
            var byStatus = new List<object>();
            var jobs = new List<object>();
            if (!TableExists("OcrJobs"))
            {
                summary = "OcrJobs table not present";
                return new
                {
                    reportCode = "DOCUMENT_OCR_STATUS",
                    title = "Document OCR Status",
                    generatedAtUtc = DateTime.UtcNow,
                    warning = "dbo.OcrJobs not found.",
                    byStatus,
                    jobs
                };
            }

            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT StatusCode, COUNT(*) FROM dbo.OcrJobs GROUP BY StatusCode ORDER BY COUNT(*) DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        byStatus.Add(new { status = r.GetString(0), count = r.GetInt32(1) });
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT TOP 40 j.OcrJobId, j.DocumentId, j.StatusCode, j.ConfidenceScore, j.CreatedDate, j.CompletedDate,
       ISNULL(d.Title, N''), ISNULL(d.FileName, N'')
FROM dbo.OcrJobs j
LEFT JOIN dbo.Documents d ON d.DocumentId = j.DocumentId
ORDER BY j.CreatedDate DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        jobs.Add(new
                        {
                            ocrJobId = r.GetInt32(0),
                            documentId = r.GetInt32(1),
                            status = r.GetString(2),
                            confidence = r.IsDBNull(3) ? (decimal?)null : r.GetDecimal(3),
                            createdDate = r.GetDateTime(4),
                            completedDate = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5),
                            title = r.GetString(6),
                            fileName = r.GetString(7)
                        });
                    }
                }
            }

            summary = string.Format("{0} OCR jobs in latest window", jobs.Count);
            return new
            {
                reportCode = "DOCUMENT_OCR_STATUS",
                title = "Document OCR Status",
                generatedAtUtc = DateTime.UtcNow,
                source = "ApexInsurance.dbo.OcrJobs",
                byStatus,
                jobs
            };
        }

        private static bool TableExists(string tableName)
        {
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT 1 FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = @t;", conn))
            {
                cmd.Parameters.AddWithValue("@t", tableName);
                return cmd.ExecuteScalar() != null;
            }
        }

        private static SqlConnection Open()
        {
            var conn = new SqlConnection(ReportingSettings.ApexConnectionString);
            conn.Open();
            return conn;
        }
    }
}
