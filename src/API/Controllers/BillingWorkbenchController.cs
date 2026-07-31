using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Http;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Invoice lifecycle + record payment (Wave 3 money realism).
    /// </summary>
    [RoutePrefix("api/browse")]
    public class BillingWorkbenchController : ApiController
    {
        public class InvoiceStatusRequest
        {
            public string StatusCode { get; set; }
        }

        public class RecordPaymentRequest
        {
            public int? InvoiceId { get; set; }
            public int? CustomerId { get; set; }
            public decimal? PaymentAmount { get; set; }
            public string PaymentMethodCode { get; set; }
            public DateTime? PaymentDate { get; set; }
            public string ReferenceNumber { get; set; }
            public string StatusCode { get; set; }
        }

        [HttpPut]
        [Route("invoices/{id:int}/status")]
        [AllowAnonymous]
        public IHttpActionResult UpdateInvoiceStatus(int id, [FromBody] InvoiceStatusRequest request)
        {
            request = request ?? new InvoiceStatusRequest();
            var next = string.IsNullOrWhiteSpace(request.StatusCode) ? null : request.StatusCode.Trim();
            if (string.IsNullOrEmpty(next))
            {
                return BadRequest("StatusCode is required.");
            }

            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Draft", "Posted", "Sent", "Open", "Partial", "Paid", "Overdue", "Cancelled", "Void"
            };
            if (!allowed.Contains(next))
            {
                return BadRequest("Unsupported invoice status.");
            }

            try
            {
                using (var conn = OpenConnection())
                {
                    string current;
                    decimal total, paid;
                    using (var cmd = new SqlCommand(@"
SELECT StatusCode, TotalAmount, AmountPaid
FROM dbo.Invoices WHERE InvoiceId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            current = r.GetString(0);
                            total = r.GetDecimal(1);
                            paid = r.GetDecimal(2);
                        }
                    }

                    var err = ValidateTransition(current, next, total, paid);
                    if (err != null) return BadRequest(err);

                    using (var upd = new SqlCommand(@"
UPDATE dbo.Invoices
SET StatusCode=@status, ModifiedDate=SYSUTCDATETIME()
WHERE InvoiceId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@status", CanonicalStatus(next));
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }

                    return Ok(new
                    {
                        id,
                        previousStatus = current,
                        status = CanonicalStatus(next),
                        balanceDue = total - paid
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("payments/record")]
        [AllowAnonymous]
        public IHttpActionResult RecordPayment([FromBody] RecordPaymentRequest request)
        {
            request = request ?? new RecordPaymentRequest();
            var amount = request.PaymentAmount.GetValueOrDefault(0m);
            if (amount <= 0m)
            {
                return BadRequest("PaymentAmount must be greater than zero.");
            }

            var method = string.IsNullOrWhiteSpace(request.PaymentMethodCode)
                ? "ACH"
                : request.PaymentMethodCode.Trim();
            var payDate = request.PaymentDate.HasValue
                ? request.PaymentDate.Value.Date
                : DateTime.UtcNow.Date;
            var payStatus = string.IsNullOrWhiteSpace(request.StatusCode)
                ? "Posted"
                : request.StatusCode.Trim();

            try
            {
                using (var conn = OpenConnection())
                using (var tx = conn.BeginTransaction())
                {
                    int customerId;
                    int? invoiceId = request.InvoiceId.HasValue && request.InvoiceId.Value > 0
                        ? request.InvoiceId
                        : null;
                    decimal invoiceTotal = 0m;
                    decimal invoicePaid = 0m;
                    string invoiceStatus = null;

                    if (invoiceId.HasValue)
                    {
                        using (var cmd = new SqlCommand(@"
SELECT CustomerId, TotalAmount, AmountPaid, StatusCode
FROM dbo.Invoices WHERE InvoiceId=@id;", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@id", invoiceId.Value);
                            using (var r = cmd.ExecuteReader())
                            {
                                if (!r.Read())
                                {
                                    tx.Rollback();
                                    return NotFound();
                                }
                                customerId = r.GetInt32(0);
                                invoiceTotal = r.GetDecimal(1);
                                invoicePaid = r.GetDecimal(2);
                                invoiceStatus = r.GetString(3);
                            }
                        }

                        if (string.Equals(invoiceStatus, "Paid", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(invoiceStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(invoiceStatus, "Void", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(invoiceStatus, "WrittenOff", StringComparison.OrdinalIgnoreCase))
                        {
                            tx.Rollback();
                            return BadRequest("Cannot allocate payment to a " + invoiceStatus + " invoice.");
                        }

                        var balance = invoiceTotal - invoicePaid;
                        if (amount > balance + 0.009m)
                        {
                            tx.Rollback();
                            return BadRequest("Payment exceeds invoice balance of " + balance.ToString("0.00") + ".");
                        }

                        if (request.CustomerId.HasValue && request.CustomerId.Value > 0
                            && request.CustomerId.Value != customerId)
                        {
                            tx.Rollback();
                            return BadRequest("CustomerId does not match the invoice customer.");
                        }
                    }
                    else
                    {
                        if (!request.CustomerId.HasValue || request.CustomerId.Value <= 0)
                        {
                            tx.Rollback();
                            return BadRequest("CustomerId is required when InvoiceId is not provided.");
                        }
                        customerId = request.CustomerId.Value;
                        using (var chk = new SqlCommand(
                            "SELECT COUNT(1) FROM dbo.Customers WHERE CustomerId=@id AND IsDeleted=0;", conn, tx))
                        {
                            chk.Parameters.AddWithValue("@id", customerId);
                            if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                            {
                                tx.Rollback();
                                return BadRequest("Customer not found.");
                            }
                        }
                    }

                    var paymentNumber = "PAY-" + payDate.ToString("yyyyMMdd") + "-"
                        + (Math.Abs(Guid.NewGuid().GetHashCode()) % 10000).ToString("D4");

                    int paymentId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Payments
(PaymentNumber, CustomerId, PaymentDate, PaymentMethodCode, PaymentAmount, ReferenceNumber, StatusCode, CreatedBy, CreatedDate)
VALUES
(@number, @cid, @pdate, @method, @amount, @ref, @status, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@number", paymentNumber);
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@pdate", payDate);
                        cmd.Parameters.AddWithValue("@method", method);
                        cmd.Parameters.AddWithValue("@amount", amount);
                        cmd.Parameters.AddWithValue("@ref",
                            string.IsNullOrWhiteSpace(request.ReferenceNumber)
                                ? (object)DBNull.Value
                                : request.ReferenceNumber.Trim());
                        cmd.Parameters.AddWithValue("@status", payStatus);
                        paymentId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    string newInvoiceStatus = null;
                    decimal? newBalance = null;
                    if (invoiceId.HasValue)
                    {
                        using (var alloc = new SqlCommand(@"
INSERT INTO dbo.PaymentAllocations (PaymentId, InvoiceId, AllocatedAmount, AllocationDate, CreatedDate)
VALUES (@pid, @iid, @amount, SYSUTCDATETIME(), SYSUTCDATETIME());", conn, tx))
                        {
                            alloc.Parameters.AddWithValue("@pid", paymentId);
                            alloc.Parameters.AddWithValue("@iid", invoiceId.Value);
                            alloc.Parameters.AddWithValue("@amount", amount);
                            alloc.ExecuteNonQuery();
                        }

                        var newPaid = invoicePaid + amount;
                        newInvoiceStatus = newPaid >= invoiceTotal - 0.009m ? "Paid" : "Partial";
                        newBalance = invoiceTotal - newPaid;

                        using (var upd = new SqlCommand(@"
UPDATE dbo.Invoices
SET AmountPaid = @paid,
    StatusCode = @status,
    ModifiedDate = SYSUTCDATETIME()
WHERE InvoiceId = @id;", conn, tx))
                        {
                            upd.Parameters.AddWithValue("@paid", newPaid);
                            upd.Parameters.AddWithValue("@status", newInvoiceStatus);
                            upd.Parameters.AddWithValue("@id", invoiceId.Value);
                            upd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    return Ok(new
                    {
                        id = paymentId,
                        paymentNumber,
                        customerId,
                        invoiceId,
                        paymentAmount = amount,
                        paymentMethod = method,
                        paymentDate = payDate,
                        status = payStatus,
                        invoiceStatus = newInvoiceStatus,
                        invoiceBalanceDue = newBalance
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static string ValidateTransition(string current, string next, decimal total, decimal paid)
        {
            var cur = CanonicalStatus(current);
            var nxt = CanonicalStatus(next);
            if (string.Equals(cur, nxt, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // Paid/Cancelled are terminal for lifecycle buttons (payments API handles Paid).
            if (string.Equals(cur, "Paid", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur, "Cancelled", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur, "Void", StringComparison.OrdinalIgnoreCase))
            {
                return "Cannot change status of a " + cur + " invoice.";
            }

            if (string.Equals(nxt, "Posted", StringComparison.OrdinalIgnoreCase)
                && !(string.Equals(cur, "Draft", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(cur, "Open", StringComparison.OrdinalIgnoreCase)))
            {
                return "Only Draft/Open invoices can be Posted.";
            }

            if (string.Equals(nxt, "Sent", StringComparison.OrdinalIgnoreCase)
                && !(string.Equals(cur, "Posted", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(cur, "Open", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(cur, "Draft", StringComparison.OrdinalIgnoreCase)))
            {
                return "Only Draft/Posted/Open invoices can be Sent.";
            }

            if (string.Equals(nxt, "Overdue", StringComparison.OrdinalIgnoreCase)
                && paid >= total)
            {
                return "Cannot mark a fully paid invoice Overdue.";
            }

            if (string.Equals(nxt, "Paid", StringComparison.OrdinalIgnoreCase) && paid < total)
            {
                return "Use Record Payment to mark Paid when balance remains.";
            }

            return null;
        }

        private static string CanonicalStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return status;
            // Normalize casing for known codes
            switch (status.Trim().ToLowerInvariant())
            {
                case "draft": return "Draft";
                case "posted": return "Posted";
                case "sent": return "Sent";
                case "open": return "Open";
                case "partial": return "Partial";
                case "paid": return "Paid";
                case "overdue": return "Overdue";
                case "cancelled": return "Cancelled";
                case "void": return "Void";
                default: return status.Trim();
            }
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
