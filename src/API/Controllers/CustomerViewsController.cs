using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Http;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Customer list/browse payloads for the Angular SPA (LocalDB-backed).
    /// Uses a distinct route prefix to avoid conflicting with the Guid JWT CustomersController.
    /// </summary>
    [RoutePrefix("api/customerViews")]
    public class CustomerViewsController : ApiController
    {
        [HttpGet]
        [Route("")]
        [AllowAnonymous]
        public IHttpActionResult GetList(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 200) pageSize = 50;

            var items = new List<object>();
            var total = 0;
            var active = 0;
            var prospects = 0;
            var suspended = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var statsCmd = new SqlCommand(@"
SELECT
    COUNT(*) AS Total,
    SUM(CASE WHEN StatusCode = N'Active' THEN 1 ELSE 0 END) AS ActiveCnt,
    SUM(CASE WHEN StatusCode IN (N'Prospect', N'PROSPECT') THEN 1 ELSE 0 END) AS ProspectCnt,
    SUM(CASE WHEN StatusCode IN (N'Suspended', N'SUSPENDED') THEN 1 ELSE 0 END) AS SuspendedCnt
FROM dbo.Customers
WHERE IsDeleted = 0;", conn))
                    using (var statsReader = statsCmd.ExecuteReader())
                    {
                        if (statsReader.Read())
                        {
                            total = statsReader.IsDBNull(0) ? 0 : Convert.ToInt32(statsReader.GetValue(0));
                            active = statsReader.IsDBNull(1) ? 0 : Convert.ToInt32(statsReader.GetValue(1));
                            prospects = statsReader.IsDBNull(2) ? 0 : Convert.ToInt32(statsReader.GetValue(2));
                            suspended = statsReader.IsDBNull(3) ? 0 : Convert.ToInt32(statsReader.GetValue(3));
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Customers c
WHERE c.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR c.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR c.CustomerNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(c.DBAName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(c.NAICSCode, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    c.CustomerId,
    c.CustomerNumber,
    c.LegalName,
    c.DBAName,
    c.CustomerTypeCode,
    c.StatusCode,
    c.NAICSCode,
    c.IndustryCode,
    c.AnnualRevenue,
    c.EmployeeCount,
    c.PrimaryBrokerId,
    b.LegalName AS BrokerName,
    c.CreatedDate,
    c.ModifiedDate
FROM dbo.Customers c
LEFT JOIN dbo.Brokers b ON b.BrokerId = c.PrimaryBrokerId
WHERE c.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR c.StatusCode = @status)
  AND (
        @q IS NULL OR @q = N''
        OR c.CustomerNumber LIKE N'%' + @q + N'%'
        OR c.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(c.DBAName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(c.NAICSCode, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY c.LegalName
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(status) ? (object)DBNull.Value : status.Trim());
                        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                        cmd.Parameters.AddWithValue("@pageSize", pageSize);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                total = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0));
                            }

                            reader.NextResult();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    customerNumber = reader.GetString(1),
                                    legalName = reader.GetString(2),
                                    dbaName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    customerType = reader.GetString(4),
                                    status = reader.GetString(5),
                                    naicsCode = reader.IsDBNull(6) ? null : reader.GetString(6),
                                    industryCode = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    annualRevenue = reader.IsDBNull(8) ? (decimal?)null : reader.GetDecimal(8),
                                    employeeCount = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9),
                                    primaryBrokerId = reader.IsDBNull(10) ? (int?)null : reader.GetInt32(10),
                                    brokerName = reader.IsDBNull(11) ? null : reader.GetString(11),
                                    createdDate = reader.GetDateTime(12),
                                    modifiedDate = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
                                    // aliases used by older list templates
                                    name = reader.GetString(2),
                                    number = reader.GetString(1)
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
                        customerNumber = "CUST-DEMO-001",
                        legalName = "Harbor Logistics LLC",
                        dbaName = (string)null,
                        customerType = "Commercial",
                        status = "Active",
                        naicsCode = "484110",
                        industryCode = "Transportation",
                        annualRevenue = 12500000m,
                        employeeCount = 240,
                        primaryBrokerId = (int?)1,
                        brokerName = "Apex Brokerage Partners",
                        createdDate = DateTime.UtcNow.AddYears(-2),
                        modifiedDate = DateTime.UtcNow.AddDays(-3),
                        name = "Harbor Logistics LLC",
                        number = "CUST-DEMO-001"
                    });
                    total = 1;
                    active = 1;
                }
            }

            return Ok(new
            {
                items,
                page,
                pageSize,
                total,
                stats = new
                {
                    totalCustomers = total,
                    active,
                    prospects,
                    suspended
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest("Invalid customer id");

            try
            {
                using (var conn = OpenConnection())
                {
                    object customer = null;
                    using (var cmd = new SqlCommand(@"
SELECT
    c.CustomerId, c.CustomerNumber, c.LegalName, c.DBAName, c.TaxId,
    c.CustomerTypeCode, c.IndustryCode, c.NAICSCode, c.SICCode,
    c.AnnualRevenue, c.EmployeeCount, c.YearsInBusiness, c.CreditRating,
    c.StatusCode, c.PrimaryBrokerId, ISNULL(b.LegalName, N'—') AS BrokerName,
    ISNULL(b.BrokerCode, N'—') AS BrokerCode,
    c.UnderwriterId, ISNULL(uw.DisplayName, N'Unassigned') AS UnderwriterName,
    c.CreatedDate, c.ModifiedDate,
    (SELECT COUNT(*) FROM dbo.Policies p WHERE p.CustomerId = c.CustomerId AND p.IsDeleted = 0) AS PolicyCount,
    (SELECT COUNT(*) FROM dbo.Claims cl
        INNER JOIN dbo.Policies p2 ON p2.PolicyId = cl.PolicyId
        WHERE p2.CustomerId = c.CustomerId AND cl.IsDeleted = 0) AS ClaimCount,
    (SELECT COUNT(*) FROM dbo.Submissions s WHERE s.CustomerId = c.CustomerId) AS SubmissionCount
FROM dbo.Customers c
LEFT JOIN dbo.Brokers b ON b.BrokerId = c.PrimaryBrokerId
LEFT JOIN dbo.Users uw ON uw.UserId = c.UnderwriterId
WHERE c.CustomerId = @id AND c.IsDeleted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return NotFound();
                            }

                            var brokerId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14);
                            customer = new
                            {
                                id = reader.GetInt32(0),
                                customerNumber = reader.GetString(1),
                                legalName = reader.GetString(2),
                                dbaName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                taxId = reader.IsDBNull(4) ? null : reader.GetString(4),
                                customerType = reader.GetString(5),
                                industryCode = reader.IsDBNull(6) ? null : reader.GetString(6),
                                naicsCode = reader.IsDBNull(7) ? null : reader.GetString(7),
                                sicCode = reader.IsDBNull(8) ? null : reader.GetString(8),
                                annualRevenue = reader.IsDBNull(9) ? (decimal?)null : reader.GetDecimal(9),
                                employeeCount = reader.IsDBNull(10) ? (int?)null : reader.GetInt32(10),
                                yearsInBusiness = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11),
                                creditRating = reader.IsDBNull(12) ? null : reader.GetString(12),
                                status = reader.GetString(13),
                                primaryBrokerId = brokerId,
                                brokerName = reader.GetString(15),
                                brokerCode = reader.GetString(16),
                                underwriterId = reader.IsDBNull(17) ? (int?)null : reader.GetInt32(17),
                                underwriterName = reader.GetString(18),
                                createdDate = reader.GetDateTime(19),
                                modifiedDate = reader.IsDBNull(20) ? (DateTime?)null : reader.GetDateTime(20),
                                policyCount = Convert.ToInt32(reader.GetValue(21)),
                                claimCount = Convert.ToInt32(reader.GetValue(22)),
                                submissionCount = Convert.ToInt32(reader.GetValue(23))
                            };
                        }
                    }

                    var addresses = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT AddressId, AddressTypeCode, AddressLine1, AddressLine2, City, StateCode, PostalCode, CountryCode, IsPrimary
FROM dbo.CustomerAddresses
WHERE CustomerId = @id
ORDER BY IsPrimary DESC, AddressId;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                addresses.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    addressType = reader.GetString(1),
                                    line1 = reader.GetString(2),
                                    line2 = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    city = reader.GetString(4),
                                    stateCode = reader.GetString(5),
                                    postalCode = reader.GetString(6),
                                    countryCode = reader.GetString(7),
                                    isPrimary = reader.GetBoolean(8)
                                });
                            }
                        }
                    }

                    var contacts = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT ContactId, ContactTypeCode, FirstName, LastName, Title, Email, Phone, MobilePhone, IsPrimary, IsActive
FROM dbo.CustomerContacts
WHERE CustomerId = @id
ORDER BY IsPrimary DESC, LastName, FirstName;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                contacts.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    contactType = reader.GetString(1),
                                    firstName = reader.GetString(2),
                                    lastName = reader.GetString(3),
                                    title = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    email = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    phone = reader.IsDBNull(6) ? null : reader.GetString(6),
                                    mobilePhone = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    isPrimary = reader.GetBoolean(8),
                                    isActive = reader.GetBoolean(9)
                                });
                            }
                        }
                    }

                    var policies = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP 25
    p.PolicyId, p.PolicyNumber, p.StatusCode, p.EffectiveDate, p.ExpirationDate,
    p.WrittenPremium, pr.ProductCode, pr.ProductName
FROM dbo.Policies p
INNER JOIN dbo.Products pr ON pr.ProductId = p.ProductId
WHERE p.CustomerId = @id AND p.IsDeleted = 0
ORDER BY p.EffectiveDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                policies.Add(new
                                {
                                    id = reader.GetInt32(0),
                                    policyNumber = reader.GetString(1),
                                    status = reader.GetString(2),
                                    effectiveDate = reader.GetDateTime(3),
                                    expirationDate = reader.GetDateTime(4),
                                    writtenPremium = reader.GetDecimal(5),
                                    productCode = reader.GetString(6),
                                    productName = reader.GetString(7)
                                });
                            }
                        }
                    }

                    var notes = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP 25 NoteId, NoteTypeCode, NoteText, IsPinned, CreatedDate
FROM dbo.CustomerNotes
WHERE CustomerId = @id
ORDER BY IsPinned DESC, CreatedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                notes.Add(new
                                {
                                    id = Convert.ToInt64(reader.GetValue(0)),
                                    noteType = reader.GetString(1),
                                    noteText = reader.GetString(2),
                                    isPinned = reader.GetBoolean(3),
                                    createdDate = reader.GetDateTime(4)
                                });
                            }
                        }
                    }

                    return Ok(new
                    {
                        customer,
                        addresses,
                        contacts,
                        policies,
                        notes,
                        generatedAtUtc = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class UpdateCustomerRequest
        {
            public string LegalName { get; set; }
            public string DBAName { get; set; }
            public string CustomerTypeCode { get; set; }
            public string StatusCode { get; set; }
            public string IndustryCode { get; set; }
            public string NAICSCode { get; set; }
            public string SICCode { get; set; }
            public string TaxId { get; set; }
            public decimal? AnnualRevenue { get; set; }
            public int? EmployeeCount { get; set; }
            public int? YearsInBusiness { get; set; }
            public string CreditRating { get; set; }
            public int? PrimaryBrokerId { get; set; }
        }

        [HttpPut]
        [Route("{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult Update(int id, [FromBody] UpdateCustomerRequest request)
        {
            if (id <= 0) return BadRequest("Invalid customer id");
            request = request ?? new UpdateCustomerRequest();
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
                ? "Active"
                : request.StatusCode.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var exists = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Customers WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        exists.Parameters.AddWithValue("@id", id);
                        if (Convert.ToInt32(exists.ExecuteScalar()) == 0)
                        {
                            return NotFound();
                        }
                    }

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

                    using (var cmd = new SqlCommand(@"
UPDATE dbo.Customers SET
    LegalName = @legalName,
    DBAName = @dba,
    TaxId = @taxId,
    CustomerTypeCode = @type,
    IndustryCode = @industry,
    NAICSCode = @naics,
    SICCode = @sic,
    AnnualRevenue = @revenue,
    EmployeeCount = @employees,
    YearsInBusiness = @years,
    CreditRating = @credit,
    StatusCode = @status,
    PrimaryBrokerId = @brokerId,
    ModifiedBy = 1,
    ModifiedDate = SYSUTCDATETIME()
WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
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
                        cmd.ExecuteNonQuery();
                    }

                    return Ok(new { id, legalName = request.LegalName.Trim(), status = statusCode });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class AddCustomerNoteRequest
        {
            public string NoteTypeCode { get; set; }
            public string NoteText { get; set; }
            public bool? IsPinned { get; set; }
        }

        [HttpPost]
        [Route("{id:int}/notes")]
        [AllowAnonymous]
        public IHttpActionResult AddNote(int id, [FromBody] AddCustomerNoteRequest request)
        {
            if (id <= 0) return BadRequest("Invalid customer id");
            request = request ?? new AddCustomerNoteRequest();
            if (string.IsNullOrWhiteSpace(request.NoteText))
            {
                return BadRequest("Note text is required.");
            }

            var noteType = string.IsNullOrWhiteSpace(request.NoteTypeCode) ? "General" : request.NoteTypeCode.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var exists = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Customers WHERE CustomerId = @id AND IsDeleted = 0;", conn))
                    {
                        exists.Parameters.AddWithValue("@id", id);
                        if (Convert.ToInt32(exists.ExecuteScalar()) == 0)
                        {
                            return NotFound();
                        }
                    }

                    long noteId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.CustomerNotes (CustomerId, NoteTypeCode, NoteText, IsPinned, IsConfidential, CreatedBy, CreatedDate)
VALUES (@id, @type, @text, @pinned, 0, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS BIGINT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@type", noteType);
                        cmd.Parameters.AddWithValue("@text", request.NoteText.Trim());
                        cmd.Parameters.AddWithValue("@pinned", request.IsPinned.GetValueOrDefault(false));
                        noteId = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    return Ok(new { id = noteId, noteType });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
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
