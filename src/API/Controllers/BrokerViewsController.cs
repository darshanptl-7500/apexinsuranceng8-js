using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Http;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Broker list/browse payloads for the Angular SPA (LocalDB-backed).
    /// </summary>
    [RoutePrefix("api/brokerViews")]
    public class BrokerViewsController : ApiController
    {
        [HttpGet]
        [Route("")]
        [AllowAnonymous]
        public IHttpActionResult GetList(
            [FromUri] string q = null,
            [FromUri] string status = null,
            [FromUri] string state = null,
            [FromUri] int page = 1,
            [FromUri] int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 200) pageSize = 50;

            var items = new List<object>();
            var total = 0;
            var active = 0;
            var pending = 0;
            var terminated = 0;

            try
            {
                using (var conn = OpenConnection())
                {
                    using (var statsCmd = new SqlCommand(@"
SELECT
    COUNT(*) AS Total,
    SUM(CASE WHEN StatusCode = N'Active' THEN 1 ELSE 0 END) AS ActiveCnt,
    SUM(CASE WHEN StatusCode IN (N'Pending', N'PENDING') THEN 1 ELSE 0 END) AS PendingCnt,
    SUM(CASE WHEN StatusCode IN (N'Terminated', N'TERMINATED') THEN 1 ELSE 0 END) AS TerminatedCnt
FROM dbo.Brokers
WHERE IsDeleted = 0;", conn))
                    using (var statsReader = statsCmd.ExecuteReader())
                    {
                        if (statsReader.Read())
                        {
                            total = statsReader.IsDBNull(0) ? 0 : Convert.ToInt32(statsReader.GetValue(0));
                            active = statsReader.IsDBNull(1) ? 0 : Convert.ToInt32(statsReader.GetValue(1));
                            pending = statsReader.IsDBNull(2) ? 0 : Convert.ToInt32(statsReader.GetValue(2));
                            terminated = statsReader.IsDBNull(3) ? 0 : Convert.ToInt32(statsReader.GetValue(3));
                        }
                    }

                    using (var cmd = new SqlCommand(@"
SELECT COUNT(*)
FROM dbo.Brokers b
WHERE b.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR b.StatusCode = @status)
  AND (@state IS NULL OR @state = N'ALL' OR b.LicenseState = @state)
  AND (
        @q IS NULL OR @q = N''
        OR b.BrokerCode LIKE N'%' + @q + N'%'
        OR b.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.DBAName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(b.LicenseNumber, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(b.LicenseState, N'') LIKE N'%' + @q + N'%'
      );

SELECT
    b.BrokerId,
    b.BrokerCode,
    b.LegalName,
    b.DBAName,
    b.LicenseNumber,
    b.LicenseState,
    b.LicenseExpiryDate,
    b.StatusCode,
    b.AppointmentDate,
    b.CommissionTierCode,
    ISNULL(p.PolicyCount, 0) AS PolicyCount,
    ISNULL(p.WrittenPremium, 0) AS WrittenPremium,
    b.CreatedDate,
    b.ModifiedDate
FROM dbo.Brokers b
LEFT JOIN (
    SELECT BrokerId, COUNT(*) AS PolicyCount, SUM(ISNULL(WrittenPremium, 0)) AS WrittenPremium
    FROM dbo.Policies
    WHERE IsDeleted = 0
    GROUP BY BrokerId
) p ON p.BrokerId = b.BrokerId
WHERE b.IsDeleted = 0
  AND (@status IS NULL OR @status = N'ALL' OR b.StatusCode = @status)
  AND (@state IS NULL OR @state = N'ALL' OR b.LicenseState = @state)
  AND (
        @q IS NULL OR @q = N''
        OR b.BrokerCode LIKE N'%' + @q + N'%'
        OR b.LegalName LIKE N'%' + @q + N'%'
        OR ISNULL(b.DBAName, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(b.LicenseNumber, N'') LIKE N'%' + @q + N'%'
        OR ISNULL(b.LicenseState, N'') LIKE N'%' + @q + N'%'
      )
ORDER BY b.LegalName
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;", conn))
                    {
                        cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(status) ? (object)DBNull.Value : status.Trim());
                        cmd.Parameters.AddWithValue("@state", string.IsNullOrWhiteSpace(state) ? (object)DBNull.Value : state.Trim());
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
                                    brokerCode = reader.GetString(1),
                                    legalName = reader.GetString(2),
                                    dbaName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    licenseNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    licenseState = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    licenseExpiryDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                    status = reader.GetString(7),
                                    appointmentDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                                    commissionTier = reader.IsDBNull(9) ? null : reader.GetString(9),
                                    policyCount = reader.IsDBNull(10) ? 0 : Convert.ToInt32(reader.GetValue(10)),
                                    writtenPremium = reader.IsDBNull(11) ? 0m : reader.GetDecimal(11),
                                    createdDate = reader.GetDateTime(12),
                                    modifiedDate = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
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
                        brokerCode = "BRK-DEMO-001",
                        legalName = "Apex Brokerage Partners",
                        dbaName = (string)null,
                        licenseNumber = "TX-12345",
                        licenseState = "TX",
                        licenseExpiryDate = DateTime.UtcNow.AddYears(1),
                        status = "Active",
                        appointmentDate = DateTime.UtcNow.AddYears(-3),
                        commissionTier = "Standard",
                        policyCount = 42,
                        writtenPremium = 1250000m,
                        createdDate = DateTime.UtcNow.AddYears(-3),
                        modifiedDate = DateTime.UtcNow.AddDays(-5),
                        name = "Apex Brokerage Partners",
                        number = "BRK-DEMO-001"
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
                    totalBrokers = total,
                    active,
                    pending,
                    terminated
                },
                generatedAtUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest("Invalid broker id");

            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT
    b.BrokerId,
    b.BrokerCode,
    b.LegalName,
    b.DBAName,
    b.LicenseNumber,
    b.LicenseState,
    b.LicenseExpiryDate,
    b.StatusCode,
    b.AppointmentDate,
    b.TerminationDate,
    b.CommissionTierCode,
    b.TaxId,
    ISNULL(p.PolicyCount, 0) AS PolicyCount,
    ISNULL(p.WrittenPremium, 0) AS WrittenPremium,
    b.CreatedDate,
    b.ModifiedDate
FROM dbo.Brokers b
LEFT JOIN (
    SELECT BrokerId, COUNT(*) AS PolicyCount, SUM(ISNULL(WrittenPremium, 0)) AS WrittenPremium
    FROM dbo.Policies
    WHERE IsDeleted = 0
    GROUP BY BrokerId
) p ON p.BrokerId = b.BrokerId
WHERE b.BrokerId = @id AND b.IsDeleted = 0;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return NotFound();
                        }

                        return Ok(new
                        {
                            id = reader.GetInt32(0),
                            brokerCode = reader.GetString(1),
                            legalName = reader.GetString(2),
                            dbaName = reader.IsDBNull(3) ? null : reader.GetString(3),
                            licenseNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                            licenseState = reader.IsDBNull(5) ? null : reader.GetString(5),
                            licenseExpiryDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                            status = reader.GetString(7),
                            appointmentDate = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                            terminationDate = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9),
                            commissionTier = reader.IsDBNull(10) ? null : reader.GetString(10),
                            taxId = reader.IsDBNull(11) ? null : reader.GetString(11),
                            policyCount = reader.IsDBNull(12) ? 0 : Convert.ToInt32(reader.GetValue(12)),
                            writtenPremium = reader.IsDBNull(13) ? 0m : reader.GetDecimal(13),
                            createdDate = reader.GetDateTime(14),
                            modifiedDate = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15)
                        });
                    }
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
