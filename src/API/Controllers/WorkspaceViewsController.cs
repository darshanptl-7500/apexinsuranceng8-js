using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Web.Http;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// User workspace memory: recent items and favorites (UWE Phase 2).
    /// </summary>
    [RoutePrefix("api/browse/workspace")]
    public class WorkspaceViewsController : ApiController
    {
        private const int MaxRecents = 30;
        private const int MaxFavorites = 50;

        [HttpGet]
        [Route("recents")]
        [AllowAnonymous]
        public IHttpActionResult GetRecents([FromUri] int? userId = null)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, userId);
                    var items = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP (@max) RecentItemId, EntityType, EntityId, Title, Subtitle, StatusCode, OpenedDate
FROM dbo.UserRecentItems
WHERE UserId = @userId
ORDER BY OpenedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", uid);
                        cmd.Parameters.AddWithValue("@max", MaxRecents);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                items.Add(MapItem(r, true));
                            }
                        }
                    }
                    return Ok(new { userId = uid, items, generatedAtUtc = DateTime.UtcNow });
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("recents")]
        [AllowAnonymous]
        public IHttpActionResult UpsertRecent([FromBody] WorkspaceItemRequest request)
        {
            request = request ?? new WorkspaceItemRequest();
            var type = NormalizeType(request.EntityType);
            if (type == null || request.EntityId <= 0)
            {
                return BadRequest("entityType and entityId are required.");
            }
            var title = string.IsNullOrWhiteSpace(request.Title)
                ? type + " #" + request.EntityId
                : request.Title.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, request.UserId);
                    using (var merge = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.UserRecentItems WHERE UserId=@userId AND EntityType=@etype AND EntityId=@eid)
BEGIN
    UPDATE dbo.UserRecentItems
    SET Title=@title, Subtitle=@subtitle, StatusCode=@status, OpenedDate=SYSUTCDATETIME()
    WHERE UserId=@userId AND EntityType=@etype AND EntityId=@eid;
END
ELSE
BEGIN
    INSERT INTO dbo.UserRecentItems (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, OpenedDate)
    VALUES (@userId, @etype, @eid, @title, @subtitle, @status, SYSUTCDATETIME());
END;", conn))
                    {
                        BindItem(merge, uid, type, request.EntityId, title, request.Subtitle, request.Status);
                        merge.ExecuteNonQuery();
                    }

                    TrimRecents(conn, uid);

                    return GetRecents(uid);
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpDelete]
        [Route("recents")]
        [AllowAnonymous]
        public IHttpActionResult ClearRecents([FromUri] int? userId = null)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, userId);
                    using (var cmd = new SqlCommand("DELETE FROM dbo.UserRecentItems WHERE UserId = @userId;", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", uid);
                        cmd.ExecuteNonQuery();
                    }
                    return Ok(new { userId = uid, items = new object[0], cleared = true });
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("favorites")]
        [AllowAnonymous]
        public IHttpActionResult GetFavorites([FromUri] int? userId = null)
        {
            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, userId);
                    var items = new List<object>();
                    using (var cmd = new SqlCommand(@"
SELECT TOP (@max) FavoriteId, EntityType, EntityId, Title, Subtitle, StatusCode, SortOrder, CreatedDate
FROM dbo.UserFavorites
WHERE UserId = @userId
ORDER BY SortOrder, CreatedDate DESC;", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", uid);
                        cmd.Parameters.AddWithValue("@max", MaxFavorites);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                items.Add(MapItem(r, false));
                            }
                        }
                    }
                    return Ok(new { userId = uid, items, generatedAtUtc = DateTime.UtcNow });
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpPost]
        [Route("favorites")]
        [AllowAnonymous]
        public IHttpActionResult AddFavorite([FromBody] WorkspaceItemRequest request)
        {
            request = request ?? new WorkspaceItemRequest();
            var type = NormalizeType(request.EntityType);
            if (type == null || request.EntityId <= 0)
            {
                return BadRequest("entityType and entityId are required.");
            }
            var title = string.IsNullOrWhiteSpace(request.Title)
                ? type + " #" + request.EntityId
                : request.Title.Trim();

            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, request.UserId);
                    var count = 0;
                    using (var cnt = new SqlCommand("SELECT COUNT(*) FROM dbo.UserFavorites WHERE UserId = @userId;", conn))
                    {
                        cnt.Parameters.AddWithValue("@userId", uid);
                        count = Convert.ToInt32(cnt.ExecuteScalar());
                    }
                    if (count >= MaxFavorites)
                    {
                        return Content(HttpStatusCode.BadRequest, new { error = "Favorite limit reached (" + MaxFavorites + ")." });
                    }

                    using (var merge = new SqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM dbo.UserFavorites WHERE UserId=@userId AND EntityType=@etype AND EntityId=@eid)
BEGIN
    DECLARE @sort INT = ISNULL((SELECT MAX(SortOrder) FROM dbo.UserFavorites WHERE UserId=@userId), 0) + 1;
    INSERT INTO dbo.UserFavorites (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, SortOrder, CreatedDate)
    VALUES (@userId, @etype, @eid, @title, @subtitle, @status, @sort, SYSUTCDATETIME());
END
ELSE
BEGIN
    UPDATE dbo.UserFavorites
    SET Title=@title, Subtitle=@subtitle, StatusCode=@status
    WHERE UserId=@userId AND EntityType=@etype AND EntityId=@eid;
END;", conn))
                    {
                        BindItem(merge, uid, type, request.EntityId, title, request.Subtitle, request.Status);
                        merge.ExecuteNonQuery();
                    }

                    return GetFavorites(uid);
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpDelete]
        [Route("favorites/{entityType}/{entityId:int}")]
        [AllowAnonymous]
        public IHttpActionResult RemoveFavorite(string entityType, int entityId, [FromUri] int? userId = null)
        {
            var type = NormalizeType(entityType);
            if (type == null || entityId <= 0) return BadRequest("Invalid favorite key.");

            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, userId);
                    using (var cmd = new SqlCommand(@"
DELETE FROM dbo.UserFavorites
WHERE UserId = @userId AND EntityType = @etype AND EntityId = @eid;", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", uid);
                        cmd.Parameters.AddWithValue("@etype", type);
                        cmd.Parameters.AddWithValue("@eid", entityId);
                        cmd.ExecuteNonQuery();
                    }
                    return GetFavorites(uid);
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        [HttpGet]
        [Route("favorites/check/{entityType}/{entityId:int}")]
        [AllowAnonymous]
        public IHttpActionResult IsFavorite(string entityType, int entityId, [FromUri] int? userId = null)
        {
            var type = NormalizeType(entityType);
            if (type == null || entityId <= 0) return BadRequest("Invalid favorite key.");
            try
            {
                using (var conn = OpenConnection())
                {
                    var uid = ResolveUserId(conn, userId);
                    using (var cmd = new SqlCommand(@"
SELECT CASE WHEN EXISTS (
    SELECT 1 FROM dbo.UserFavorites WHERE UserId=@userId AND EntityType=@etype AND EntityId=@eid
) THEN 1 ELSE 0 END;", conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", uid);
                        cmd.Parameters.AddWithValue("@etype", type);
                        cmd.Parameters.AddWithValue("@eid", entityId);
                        var isFav = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                        return Ok(new { userId = uid, entityType = type, entityId, isFavorite = isFav });
                    }
                }
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { error = ex.Message });
            }
        }

        private static void TrimRecents(SqlConnection conn, int userId)
        {
            using (var cmd = new SqlCommand(@"
;WITH ranked AS (
    SELECT RecentItemId,
           ROW_NUMBER() OVER (ORDER BY OpenedDate DESC) AS rn
    FROM dbo.UserRecentItems
    WHERE UserId = @userId
)
DELETE FROM ranked WHERE rn > @max;", conn))
            {
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@max", MaxRecents);
                cmd.ExecuteNonQuery();
            }
        }

        private static object MapItem(SqlDataReader r, bool isRecent)
        {
            var entityType = r.GetString(1);
            var entityId = r.GetInt32(2);
            return new
            {
                id = Convert.ToInt32(r.GetValue(0)),
                entityType,
                entityId,
                title = r.GetString(3),
                subtitle = r.IsDBNull(4) ? null : r.GetString(4),
                status = r.IsDBNull(5) ? null : r.GetString(5),
                openedAt = isRecent ? (DateTime?)r.GetDateTime(6) : null,
                sortOrder = isRecent ? (int?)null : (r.FieldCount > 6 && !r.IsDBNull(6) ? r.GetInt32(6) : 0),
                createdDate = !isRecent && r.FieldCount > 7 && !r.IsDBNull(7) ? (DateTime?)r.GetDateTime(7) : null,
                sref = "app.workbench.record",
                srefParams = new { type = entityType, id = entityId, tab = "overview" }
            };
        }

        private static void BindItem(SqlCommand cmd, int userId, string type, int entityId, string title, string subtitle, string status)
        {
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@etype", type);
            cmd.Parameters.AddWithValue("@eid", entityId);
            cmd.Parameters.AddWithValue("@title", title.Length > 300 ? title.Substring(0, 300) : title);
            cmd.Parameters.AddWithValue("@subtitle", string.IsNullOrWhiteSpace(subtitle) ? (object)DBNull.Value : subtitle.Trim());
            cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(status) ? (object)DBNull.Value : status.Trim());
        }

        private int ResolveUserId(SqlConnection conn, int? requested)
        {
            if (requested.HasValue && requested.Value > 0) return requested.Value;

            IEnumerable<string> headerVals;
            if (Request != null && Request.Headers.TryGetValues("X-User-Id", out headerVals))
            {
                int fromHeader;
                if (int.TryParse(headerVals.FirstOrDefault(), out fromHeader) && fromHeader > 0)
                {
                    return fromHeader;
                }
            }

            var fallback = ScalarInt(conn, "SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId");
            return fallback > 0 ? fallback : 1;
        }

        private static string NormalizeType(string type)
        {
            return WorkbenchEntityTypes.Normalize(type);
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

        public class WorkspaceItemRequest
        {
            public int? UserId { get; set; }
            public string EntityType { get; set; }
            public int EntityId { get; set; }
            public string Title { get; set; }
            public string Subtitle { get; set; }
            public string Status { get; set; }
        }
    }
}
