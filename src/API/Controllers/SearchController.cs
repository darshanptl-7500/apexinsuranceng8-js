using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/search")]
    [JwtAuthentication]
    public class SearchController : BaseApiController
    {
        private readonly ISearchService _searchService;
        private readonly ISavedSearchesService _savedSearchesService;

        public SearchController(ISearchService searchService, ISavedSearchesService savedSearchesService)
        {
            _searchService = searchService;
            _savedSearchesService = savedSearchesService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GlobalSearch([FromUri] string q, [FromUri] string entityType = null, [FromUri] int page = 1)
        {
            var query = string.IsNullOrWhiteSpace(entityType) ? q : q + "|type:" + entityType;
            return FromResult(_searchService.Search(query, page, 25));
        }

        [HttpGet]
        [Route("advanced")]
        public IHttpActionResult AdvancedSearch(
            [FromUri] string q,
            [FromUri] string entityType = null,
            [FromUri] string status = null,
            [FromUri] string from = null,
            [FromUri] string to = null,
            [FromUri] int page = 1)
        {
            var query = string.Join("|", new[] { q, entityType, status, from, to });
            return FromResult(_searchService.Search(query, page, 25));
        }

        [HttpGet]
        [Route("saved")]
        public IHttpActionResult GetSavedSearches([FromUri] int page = 1)
        {
            return FromResult(_savedSearchesService.Search(null, page, 50));
        }

        [HttpPost]
        [Route("saved")]
        public IHttpActionResult SaveSearch([FromBody] System.Collections.Generic.Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Saved search payload required.");
            model["id"] = System.Guid.NewGuid().ToString("N");
            return Ok(model);
        }

        [HttpDelete]
        [Route("saved/{id}")]
        public IHttpActionResult DeleteSavedSearch(string id)
        {
            return Ok(new { id, deleted = true });
        }
    }
}
