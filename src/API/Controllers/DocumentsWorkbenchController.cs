using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Http;
using Apex.Infrastructure.Jobs;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// Document versioning, OCR metadata, approval, and sharing enhancements.
    /// </summary>
    [RoutePrefix("api/browse/documents")]
    public class DocumentsWorkbenchController : ApiController
    {
        [HttpGet]
        [Route("categories")]
        [AllowAnonymous]
        public IHttpActionResult GetCategories()
        {
            var items = new List<object>();
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT DocumentTypeCode, COUNT(*) AS Cnt
FROM dbo.Documents
WHERE IsDeleted = 0
GROUP BY DocumentTypeCode
ORDER BY DocumentTypeCode;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var code = r.IsDBNull(0) ? "Other" : r.GetString(0);
                        existing.Add(code);
                        items.Add(new { code, count = Convert.ToInt32(r.GetValue(1)) });
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }

            foreach (var d in new[] { "Policy", "Claim", "Underwriting", "Billing", "Correspondence", "Other" })
            {
                if (!existing.Contains(d))
                    items.Add(new { code = d, count = 0 });
            }

            return Ok(new { items, generatedAtUtc = DateTime.UtcNow });
        }

        public class CreateDocumentRequest
        {
            public string Title { get; set; }
            public string DocumentTypeCode { get; set; }
            public string FileName { get; set; }
            public string MimeType { get; set; }
            public long? FileSizeBytes { get; set; }
            public string StatusCode { get; set; }
            public string EntityType { get; set; }
            public int? EntityId { get; set; }
            public bool? QueueOcr { get; set; }
        }

        [HttpPost]
        [Route("create")]
        [AllowAnonymous]
        public IHttpActionResult CreateDocument([FromBody] CreateDocumentRequest request)
        {
            request = request ?? new CreateDocumentRequest();
            if (string.IsNullOrWhiteSpace(request.Title))
                return BadRequest("Title is required.");
            if (string.IsNullOrWhiteSpace(request.FileName))
                return BadRequest("File name is required.");

            var category = string.IsNullOrWhiteSpace(request.DocumentTypeCode)
                ? "Other"
                : request.DocumentTypeCode.Trim();
            var fileName = request.FileName.Trim();
            var mime = string.IsNullOrWhiteSpace(request.MimeType)
                ? InferMimeType(fileName)
                : request.MimeType.Trim();
            var size = request.FileSizeBytes.GetValueOrDefault(0);
            if (size < 0) size = 0;
            var status = string.IsNullOrWhiteSpace(request.StatusCode)
                ? "Pending"
                : request.StatusCode.Trim();
            var title = request.Title.Trim();
            if (title.Length > 500) title = title.Substring(0, 500);
            if (fileName.Length > 260) fileName = fileName.Substring(0, 260);

            var entityType = string.IsNullOrWhiteSpace(request.EntityType) ? null : request.EntityType.Trim();
            var entityId = request.EntityId.GetValueOrDefault(0);
            if (!string.IsNullOrEmpty(entityType) && entityId <= 0)
                return BadRequest("Entity id is required when linking to an entity.");

            try
            {
                using (var conn = OpenConnection())
                {
                    var storagePath = string.Format(
                        "localdb://documents/{0:yyyy}/{1}/{2}",
                        DateTime.UtcNow,
                        Guid.NewGuid().ToString("N"),
                        fileName);

                    int documentId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Documents
(DocumentTypeCode, Title, FileName, MimeType, FileSizeBytes, StoragePath, StatusCode, IsDeleted, CreatedBy, CreatedDate)
VALUES
(@type, @title, @file, @mime, @size, @path, @status, 0, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@type", category);
                        cmd.Parameters.AddWithValue("@title", title);
                        cmd.Parameters.AddWithValue("@file", fileName);
                        cmd.Parameters.AddWithValue("@mime", mime);
                        cmd.Parameters.AddWithValue("@size", size);
                        cmd.Parameters.AddWithValue("@path", storagePath);
                        cmd.Parameters.AddWithValue("@status", status);
                        documentId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var ver = new SqlCommand(@"
INSERT INTO dbo.DocumentVersions
(DocumentId, VersionNumber, FileName, StoragePath, FileSizeBytes, UploadedBy, UploadedDate)
VALUES
(@id, 1, @file, @path, @size, 1, SYSUTCDATETIME());", conn))
                    {
                        ver.Parameters.AddWithValue("@id", documentId);
                        ver.Parameters.AddWithValue("@file", fileName);
                        ver.Parameters.AddWithValue("@path", storagePath);
                        ver.Parameters.AddWithValue("@size", size);
                        ver.ExecuteNonQuery();
                    }

                    int? linkId = null;
                    if (!string.IsNullOrEmpty(entityType) && entityId > 0)
                    {
                        using (var link = new SqlCommand(@"
INSERT INTO dbo.DocumentLinks
(DocumentId, EntityType, EntityId, LinkTypeCode, CreatedBy, CreatedDate)
VALUES
(@id, @etype, @eid, N'Attachment', 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                        {
                            link.Parameters.AddWithValue("@id", documentId);
                            link.Parameters.AddWithValue("@etype", entityType);
                            link.Parameters.AddWithValue("@eid", entityId);
                            linkId = Convert.ToInt32(link.ExecuteScalar());
                        }
                    }

                    int? ocrJobId = null;
                    if (request.QueueOcr.GetValueOrDefault(false))
                    {
                        using (var ocr = new SqlCommand(@"
INSERT INTO dbo.OcrJobs (DocumentId, StatusCode, StartedDate, CompletedDate, ExtractedText, ConfidenceScore, CreatedDate)
VALUES (@id, N'Pending', NULL, NULL, NULL, NULL, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                        {
                            ocr.Parameters.AddWithValue("@id", documentId);
                            ocrJobId = Convert.ToInt32(ocr.ExecuteScalar());
                        }

                        if (ocrJobId.HasValue)
                        {
                            OcrProcessingJob.EnqueueJob(ocrJobId.Value);
                        }
                    }

                    return Ok(new
                    {
                        id = documentId,
                        title,
                        category,
                        status,
                        fileName,
                        mimeType = mime,
                        fileSizeBytes = size,
                        storagePath,
                        versionNumber = 1,
                        linkId,
                        ocrJobId,
                        ocrStatus = ocrJobId.HasValue ? "Pending" : (string)null,
                        source = "database"
                    });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static string InferMimeType(string fileName)
        {
            var ext = System.IO.Path.GetExtension(fileName ?? "").ToLowerInvariant();
            switch (ext)
            {
                case ".pdf": return "application/pdf";
                case ".doc": return "application/msword";
                case ".docx": return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                case ".xls": return "application/vnd.ms-excel";
                case ".xlsx": return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".gif": return "image/gif";
                case ".txt": return "text/plain";
                case ".csv": return "text/csv";
                default: return "application/octet-stream";
            }
        }

        [HttpGet]
        [Route("{id:int}")]
        [AllowAnonymous]
        public IHttpActionResult GetDocument(int id)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    object doc = null;
                    using (var cmd = new SqlCommand(@"
SELECT DocumentId, Title, DocumentTypeCode, StatusCode, MimeType, FileSizeBytes, FileName, CreatedDate
FROM dbo.Documents WHERE DocumentId=@id AND IsDeleted=0;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            doc = new
                            {
                                id = r.GetInt32(0),
                                name = r.GetString(1),
                                category = r.GetString(2),
                                status = r.GetString(3),
                                mimeType = r.GetString(4),
                                fileSizeBytes = r.GetInt64(5),
                                fileName = r.GetString(6),
                                createdDate = r.GetDateTime(7)
                            };
                        }
                    }

                    var versions = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT DocumentVersionId, VersionNumber, FileName, FileSizeBytes, UploadedDate
FROM dbo.DocumentVersions WHERE DocumentId=@id ORDER BY VersionNumber DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                versions.Add(new
                                {
                                    id = r.GetInt32(0),
                                    versionNumber = r.GetInt32(1),
                                    fileName = r.GetString(2),
                                    fileSizeBytes = r.GetInt64(3),
                                    createdDate = r.GetDateTime(4),
                                    changeDescription = "Version " + r.GetInt32(1)
                                });
                            }
                        }
                    }

                    var ocr = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT OcrJobId, StatusCode, ISNULL(ErrorMessage,N''), CreatedDate, CompletedDate,
       ISNULL(ExtractedText,N''), ConfidenceScore
FROM dbo.OcrJobs WHERE DocumentId=@id ORDER BY CreatedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                ocr.Add(new
                                {
                                    id = r.GetInt32(0),
                                    status = r.GetString(1),
                                    errorMessage = r.GetString(2),
                                    createdDate = r.GetDateTime(3),
                                    completedDate = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4),
                                    extractedText = r.GetString(5),
                                    confidenceScore = r.IsDBNull(6) ? (decimal?)null : r.GetDecimal(6)
                                });
                            }
                        }
                    }

                    var metadata = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT MetadataId, MetadataKey, MetadataValue FROM dbo.DocumentMetadata WHERE DocumentId=@id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                metadata.Add(new
                                {
                                    id = r.GetInt32(0),
                                    key = r.GetString(1),
                                    value = r.IsDBNull(2) ? null : r.GetString(2)
                                });
                            }
                        }
                    }

                    var approvals = LoadApprovals(conn, id);
                    var shares = LoadShares(conn, id);

                    return Ok(new { document = doc, versions, ocrJobs = ocr, metadata, approvals, shares, generatedAtUtc = DateTime.UtcNow });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class NewVersionRequest
        {
            public string ChangeDescription { get; set; }
            public string FileName { get; set; }
            public long? FileSizeBytes { get; set; }
        }

        [HttpPost]
        [Route("{id:int}/versions")]
        [AllowAnonymous]
        public IHttpActionResult AddVersion(int id, [FromBody] NewVersionRequest request)
        {
            request = request ?? new NewVersionRequest();
            try
            {
                using (var conn = OpenConnection())
                {
                    string fileName = null;
                    string storagePath = null;
                    long size = request.FileSizeBytes.GetValueOrDefault(0);
                    using (var lookup = new SqlCommand(
                        "SELECT FileName, StoragePath, FileSizeBytes FROM dbo.Documents WHERE DocumentId=@id AND IsDeleted=0;", conn))
                    {
                        lookup.Parameters.AddWithValue("@id", id);
                        using (var r = lookup.ExecuteReader())
                        {
                            if (!r.Read()) return NotFound();
                            fileName = string.IsNullOrWhiteSpace(request.FileName) ? r.GetString(0) : request.FileName.Trim();
                            storagePath = r.GetString(1);
                            if (size <= 0) size = r.GetInt64(2);
                        }
                    }

                    int next = 1;
                    using (var ver = new SqlCommand(
                        "SELECT ISNULL(MAX(VersionNumber),0)+1 FROM dbo.DocumentVersions WHERE DocumentId=@id;", conn))
                    {
                        ver.Parameters.AddWithValue("@id", id);
                        next = Convert.ToInt32(ver.ExecuteScalar());
                    }

                    var path = storagePath + ".v" + next;
                    int versionId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.DocumentVersions (DocumentId, VersionNumber, FileName, StoragePath, FileSizeBytes, UploadedBy, UploadedDate)
VALUES (@id, @num, @file, @path, @size, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@num", next);
                        cmd.Parameters.AddWithValue("@file", fileName);
                        cmd.Parameters.AddWithValue("@path", path);
                        cmd.Parameters.AddWithValue("@size", size);
                        versionId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (!string.IsNullOrWhiteSpace(request.ChangeDescription))
                    {
                        using (var meta = new SqlCommand(@"
INSERT INTO dbo.DocumentMetadata (DocumentId, MetadataKey, MetadataValue, CreatedDate)
VALUES (@id, @key, @val, SYSUTCDATETIME());", conn))
                        {
                            meta.Parameters.AddWithValue("@id", id);
                            meta.Parameters.AddWithValue("@key", "versionNote_" + next);
                            meta.Parameters.AddWithValue("@val", request.ChangeDescription.Trim());
                            meta.ExecuteNonQuery();
                        }
                    }

                    return Ok(new { id = versionId, versionNumber = next });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class OcrRequest
        {
            public string StatusCode { get; set; }
            public string ExtractedText { get; set; }
        }

        [HttpPost]
        [Route("{id:int}/ocr")]
        [AllowAnonymous]
        public IHttpActionResult QueueOcr(int id, [FromBody] OcrRequest request)
        {
            request = request ?? new OcrRequest();
            // Default: queue as Pending for the simulator. Explicit Completed/Failed still allowed for demos.
            var status = string.IsNullOrWhiteSpace(request.StatusCode) ? "Pending" : request.StatusCode.Trim();
            if (string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase))
            {
                status = "Pending";
            }

            var hintText = string.IsNullOrWhiteSpace(request.ExtractedText) ? null : request.ExtractedText.Trim();
            var immediateTerminal = string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase);

            try
            {
                using (var conn = OpenConnection())
                {
                    if (!DocExists(conn, id)) return NotFound();
                    int jobId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.OcrJobs (DocumentId, StatusCode, StartedDate, CompletedDate, ExtractedText, ConfidenceScore, ErrorMessage, CreatedDate)
VALUES (
  @id,
  @status,
  CASE WHEN @status = N'Processing' THEN SYSUTCDATETIME() ELSE NULL END,
  CASE WHEN @status IN (N'Completed', N'Failed') THEN SYSUTCDATETIME() ELSE NULL END,
  @text,
  CASE WHEN @status = N'Completed' THEN CAST(92.50 AS DECIMAL(5,2)) ELSE NULL END,
  CASE WHEN @status = N'Failed' THEN N'Manual failed status from UI' ELSE NULL END,
  SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@text",
                            (object)hintText ?? (immediateTerminal && string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)
                                ? (object)("OCR sample text for document " + id)
                                : DBNull.Value));
                        jobId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (!immediateTerminal)
                    {
                        OcrProcessingJob.EnqueueJob(jobId);
                    }
                    else if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) && hintText != null)
                    {
                        using (var meta = new SqlCommand(@"
INSERT INTO dbo.DocumentMetadata (DocumentId, MetadataKey, MetadataValue, CreatedDate)
VALUES (@id, N'ocrText', @val, SYSUTCDATETIME());", conn))
                        {
                            meta.Parameters.AddWithValue("@id", id);
                            meta.Parameters.AddWithValue("@val", hintText.Length > 4000 ? hintText.Substring(0, 4000) : hintText);
                            meta.ExecuteNonQuery();
                        }
                    }

                    return Ok(new { id = jobId, status, simulatorQueued = !immediateTerminal });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class ApprovalRequest
        {
            public string StatusCode { get; set; }
            public string DecisionNotes { get; set; }
        }

        [HttpPost]
        [Route("{id:int}/approvals")]
        [AllowAnonymous]
        public IHttpActionResult ApproveDocument(int id, [FromBody] ApprovalRequest request)
        {
            request = request ?? new ApprovalRequest();
            var status = string.IsNullOrWhiteSpace(request.StatusCode) ? "Approved" : request.StatusCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!DocExists(conn, id)) return NotFound();
                    EnsureEnhancementTables(conn);
                    int approvalId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.DocumentApprovals (DocumentId, StatusCode, DecisionNotes, DecidedBy, DecisionDate, CreatedDate)
VALUES (@id, @status, @notes, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@notes",
                            string.IsNullOrWhiteSpace(request.DecisionNotes) ? (object)DBNull.Value : request.DecisionNotes.Trim());
                        approvalId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using (var upd = new SqlCommand(
                        "UPDATE dbo.Documents SET StatusCode=@status, ModifiedDate=SYSUTCDATETIME() WHERE DocumentId=@id;", conn))
                    {
                        upd.Parameters.AddWithValue("@status", status);
                        upd.Parameters.AddWithValue("@id", id);
                        upd.ExecuteNonQuery();
                    }
                    return Ok(new { id = approvalId, status });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        public class ShareRequest
        {
            public string SharedWithEmail { get; set; }
            public string AccessLevelCode { get; set; }
            public DateTime? ExpiresOn { get; set; }
        }

        [HttpPost]
        [Route("{id:int}/shares")]
        [AllowAnonymous]
        public IHttpActionResult ShareDocument(int id, [FromBody] ShareRequest request)
        {
            request = request ?? new ShareRequest();
            if (string.IsNullOrWhiteSpace(request.SharedWithEmail))
                return BadRequest("Email is required.");
            var access = string.IsNullOrWhiteSpace(request.AccessLevelCode) ? "Read" : request.AccessLevelCode.Trim();
            try
            {
                using (var conn = OpenConnection())
                {
                    if (!DocExists(conn, id)) return NotFound();
                    EnsureEnhancementTables(conn);
                    int shareId;
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.DocumentShares (DocumentId, SharedWithEmail, AccessLevelCode, ExpiresOn, CreatedBy, CreatedDate)
VALUES (@id, @email, @access, @exp, 1, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@email", request.SharedWithEmail.Trim());
                        cmd.Parameters.AddWithValue("@access", access);
                        cmd.Parameters.AddWithValue("@exp",
                            request.ExpiresOn.HasValue ? (object)request.ExpiresOn.Value.Date : DBNull.Value);
                        shareId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    return Ok(new { id = shareId, sharedWithEmail = request.SharedWithEmail.Trim(), accessLevel = access });
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("ocr-queue")]
        [AllowAnonymous]
        public IHttpActionResult GetOcrQueue()
        {
            var items = new List<object>();
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(@"
SELECT TOP 50 j.OcrJobId, j.DocumentId, d.Title, j.StatusCode, j.CreatedDate, j.CompletedDate,
       j.ConfidenceScore, ISNULL(j.ErrorMessage, N'')
FROM dbo.OcrJobs j
INNER JOIN dbo.Documents d ON d.DocumentId = j.DocumentId
ORDER BY j.CreatedDate DESC;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(new
                        {
                            id = r.GetInt32(0),
                            documentId = r.GetInt32(1),
                            documentName = r.GetString(2),
                            status = r.GetString(3),
                            createdDate = r.GetDateTime(4),
                            completedDate = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5),
                            confidenceScore = r.IsDBNull(6) ? (decimal?)null : r.GetDecimal(6),
                            errorMessage = r.GetString(7)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
            return Ok(new { items, generatedAtUtc = DateTime.UtcNow, simulator = true });
        }

        [HttpPost]
        [Route("ocr-queue/{jobId:int}/retry")]
        [AllowAnonymous]
        public IHttpActionResult RetryOcrJob(int jobId)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    int rows;
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.OcrJobs
SET StatusCode = N'Pending',
    StartedDate = NULL,
    CompletedDate = NULL,
    ConfidenceScore = NULL,
    ErrorMessage = NULL,
    ExtractedText = NULL
WHERE OcrJobId = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", jobId);
                        rows = cmd.ExecuteNonQuery();
                    }

                    if (rows == 0)
                    {
                        return NotFound();
                    }
                }

                OcrProcessingJob.EnqueueJob(jobId);
                return Ok(new { jobId, status = "Pending", simulatorQueued = true });
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("ocr-queue/process-pending")]
        [AllowAnonymous]
        public IHttpActionResult ProcessPendingOcr()
        {
            try
            {
                var count = OcrProcessingJob.ProcessPendingBatch(25);
                return Ok(new { processed = count, generatedAtUtc = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                return Content(System.Net.HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static List<object> LoadApprovals(SqlConnection conn, int id)
        {
            var items = new List<object>();
            try
            {
                using (var cmd = new SqlCommand(@"
SELECT DocumentApprovalId, StatusCode, ISNULL(DecisionNotes,N''), DecisionDate, CreatedDate
FROM dbo.DocumentApprovals WHERE DocumentId=@id ORDER BY CreatedDate DESC;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            items.Add(new
                            {
                                id = r.GetInt32(0),
                                status = r.GetString(1),
                                notes = r.GetString(2),
                                decisionDate = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3),
                                createdDate = r.GetDateTime(4)
                            });
                        }
                    }
                }
            }
            catch { }
            return items;
        }

        private static List<object> LoadShares(SqlConnection conn, int id)
        {
            var items = new List<object>();
            try
            {
                using (var cmd = new SqlCommand(@"
SELECT DocumentShareId, SharedWithEmail, AccessLevelCode, ExpiresOn, CreatedDate
FROM dbo.DocumentShares WHERE DocumentId=@id ORDER BY CreatedDate DESC;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            items.Add(new
                            {
                                id = r.GetInt32(0),
                                sharedWithEmail = r.GetString(1),
                                accessLevel = r.GetString(2),
                                expiresOn = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3),
                                createdDate = r.GetDateTime(4)
                            });
                        }
                    }
                }
            }
            catch { }
            return items;
        }

        private static void EnsureEnhancementTables(SqlConnection conn)
        {
            using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.DocumentApprovals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentApprovals (
        DocumentApprovalId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        DocumentId INT NOT NULL,
        StatusCode NVARCHAR(20) NOT NULL,
        DecisionNotes NVARCHAR(1000) NULL,
        DecidedBy INT NULL,
        DecisionDate DATETIME2(0) NULL,
        CreatedDate DATETIME2(0) NOT NULL DEFAULT (SYSUTCDATETIME())
    );
END
IF OBJECT_ID(N'dbo.DocumentShares', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentShares (
        DocumentShareId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        DocumentId INT NOT NULL,
        SharedWithEmail NVARCHAR(256) NOT NULL,
        AccessLevelCode NVARCHAR(20) NOT NULL DEFAULT (N'Read'),
        ExpiresOn DATE NULL,
        CreatedBy INT NULL,
        CreatedDate DATETIME2(0) NOT NULL DEFAULT (SYSUTCDATETIME())
    );
END
IF OBJECT_ID(N'dbo.QuoteVersions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.QuoteVersions (
        QuoteVersionId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        QuoteId INT NOT NULL,
        VersionNumber INT NOT NULL,
        QuotedPremium DECIMAL(18,2) NOT NULL,
        StatusCode NVARCHAR(20) NOT NULL,
        ChangeDescription NVARCHAR(500) NULL,
        CreatedBy INT NULL,
        CreatedDate DATETIME2(0) NOT NULL DEFAULT (SYSUTCDATETIME())
    );
END
IF OBJECT_ID(N'dbo.UwAuthorityLimits', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UwAuthorityLimits (
        AuthorityLimitId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RoleCode NVARCHAR(30) NOT NULL,
        ProductId INT NULL,
        MaxPremium DECIMAL(18,2) NOT NULL,
        MaxLimit DECIMAL(18,2) NULL,
        IsActive BIT NOT NULL DEFAULT (1),
        CreatedDate DATETIME2(0) NOT NULL DEFAULT (SYSUTCDATETIME())
    );
    INSERT INTO dbo.UwAuthorityLimits (RoleCode, ProductId, MaxPremium, MaxLimit, IsActive)
    VALUES (N'UNDERWRITER', NULL, 100000, 1000000, 1), (N'ADMIN', NULL, 999999999, 999999999, 1);
END
", conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static bool DocExists(SqlConnection conn, int id)
        {
            using (var chk = new SqlCommand("SELECT COUNT(1) FROM dbo.Documents WHERE DocumentId=@id AND IsDeleted=0;", conn))
            {
                chk.Parameters.AddWithValue("@id", id);
                return Convert.ToInt32(chk.ExecuteScalar()) > 0;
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
