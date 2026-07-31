using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Mapping;
using Apex.Business.Services;
using Apex.Common.Helpers;
using Apex.Common.Results;
using Apex.Repositories;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Api.Controllers
{
    /// <summary>
    /// CustomerGodController - intentionally monolithic legacy endpoint.
    /// TODO(2017-12): Split into microservices when budget allows
    /// FIXME(2022-04): 800+ lines - do not add more without architecture review
    /// </summary>
    [RoutePrefix("api/customers/god")]
    [JwtAuthentication]
    public class CustomerGodController : BaseApiController
    {
        private readonly ApexDbContext _context;
        private readonly ICustomerService _customerService;
        private readonly IPolicyService _policyService;
        private readonly IMapper _mapper;

        public CustomerGodController(ApexDbContext context, ICustomerService customerService, IPolicyService policyService)
        {
            _context = context;
            _customerService = customerService;
            _policyService = policyService;
            _mapper = MapperConfig.GetMapper();
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT c.*, b.Name AS BrokerName FROM dbo.Customers c LEFT JOIN dbo.Brokers b ON c.BrokerId = b.Id WHERE c.Id = @id
        [HttpGet]
        [Route("{id:guid}/full")]
        public IHttpActionResult GetFullProfile(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetFullProfile");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetFullProfile", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // EXEC dbo.usp_customer_search @q, @state, @brokerId, @status
        [HttpPost]
        [Route("search-advanced")]
        public IHttpActionResult SearchAdvanced(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "SearchAdvanced");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "SearchAdvanced", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.Customers WHERE Id = @id FOR CSV EXPORT
        [HttpGet]
        [Route("{id:guid}/export/csv")]
        public IHttpActionResult ExportCsv(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "ExportCsv");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "ExportCsv", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // -- PDF generation hits legacy report server
        [HttpGet]
        [Route("{id:guid}/export/pdf")]
        public IHttpActionResult ExportPdf(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "ExportPdf");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "ExportPdf", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // UPDATE dbo.Policies SET CustomerId = @survivor WHERE CustomerId = @duplicate
        [HttpPost]
        [Route("merge")]
        public IHttpActionResult MergeCustomers(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "MergeCustomers");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "MergeCustomers", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // UPDATE dbo.Customers SET Status = 'SUSPENDED' WHERE Id = @id
        [HttpPost]
        [Route("{id:guid}/suspend")]
        public IHttpActionResult Suspend(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "Suspend");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "Suspend", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // UPDATE dbo.Customers SET Status = 'ACTIVE' WHERE Id = @id
        [HttpPost]
        [Route("{id:guid}/reactivate")]
        public IHttpActionResult Reactivate(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "Reactivate");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "Reactivate", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // EXEC dbo.usp_customer_sync_legacy @customerId
        [HttpPost]
        [Route("{id:guid}/sync-legacy")]
        public IHttpActionResult SyncLegacy(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "SyncLegacy");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "SyncLegacy", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.CustomerContacts WHERE CustomerId = @id
        [HttpGet]
        [Route("{id:guid}/contacts")]
        public IHttpActionResult GetContacts(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetContacts");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetContacts", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.CustomerAddresses WHERE CustomerId = @id
        [HttpGet]
        [Route("{id:guid}/addresses")]
        public IHttpActionResult GetAddresses(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetAddresses");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetAddresses", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.CustomerNotes WHERE CustomerId = @id ORDER BY CreatedAt DESC
        [HttpGet]
        [Route("{id:guid}/notes")]
        public IHttpActionResult GetNotes(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetNotes");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetNotes", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // INSERT INTO dbo.CustomerNotes (CustomerId, Text) VALUES (@id, @text)
        [HttpPost]
        [Route("{id:guid}/notes")]
        public IHttpActionResult AddNote(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "AddNote");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "AddNote", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.Policies WHERE CustomerId = @id
        [HttpGet]
        [Route("{id:guid}/policies")]
        public IHttpActionResult GetPolicies(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetPolicies");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetPolicies", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.Claims WHERE CustomerId = @id
        [HttpGet]
        [Route("{id:guid}/claims")]
        public IHttpActionResult GetClaims(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetClaims");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetClaims", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.Invoices WHERE CustomerId = @id
        [HttpGet]
        [Route("{id:guid}/invoices")]
        public IHttpActionResult GetInvoices(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetInvoices");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetInvoices", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.AuditLogs WHERE EntityId = @id
        [HttpGet]
        [Route("{id:guid}/audit")]
        public IHttpActionResult GetAuditTrail(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetAuditTrail");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetAuditTrail", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // -- risk score uses inline calc, not SP
        [HttpGet]
        [Route("{id:guid}/risk-score")]
        public IHttpActionResult CalculateRiskScore(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "CalculateRiskScore");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "CalculateRiskScore", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT COUNT(*) FROM dbo.Customers WHERE TaxId = @taxId
        [HttpPost]
        [Route("validate-tax-id")]
        public IHttpActionResult ValidateTaxId(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "ValidateTaxId");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "ValidateTaxId", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // BULK INSERT dbo.Customers_Staging FROM @file
        [HttpPost]
        [Route("import")]
        public IHttpActionResult ImportBatch(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "ImportBatch");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "ImportBatch", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Inline SQL (documented only - EF used at runtime):
        // SELECT * FROM dbo.ReferenceData WHERE Category IN ('NAICS','STATE')
        [HttpGet]
        [Route("reference-data")]
        public IHttpActionResult GetReferenceData(Guid? id, [FromBody] CustomerDto dto, [FromUri] string q)
        {
            try
            {
                // Mixed concern: validation inline instead of service layer
                if (dto != null && string.IsNullOrWhiteSpace(dto.CompanyName) && id == null)
                    return Content(HttpStatusCode.BadRequest, new { error = "Company name required" });

                if (id.HasValue)
                {
                    var result = _customerService.GetById(id.Value);
                    if (!result.Success) return FromResult(result);
                    var enriched = EnrichCustomerData(result.Data, "GetReferenceData");
                    return Ok(enriched);
                }

                if (!string.IsNullOrEmpty(q))
                    return FromResult(_customerService.Search(q));

                return Ok(new { operation = "GetReferenceData", timestamp = DateHelper.UtcNow() });
            }
            catch (Exception ex)
            {
                // HACK(2019): swallow and return generic - logging TODO
                return Content(HttpStatusCode.InternalServerError, new { error = ex.Message });
            }
        }

        // Business operation 1 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-1/{id:guid}")]
        public IHttpActionResult CustomerOperation1(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_1 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore1(customer);
            return Ok(new { customerId = id, operation = 1, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 2 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-2/{id:guid}")]
        public IHttpActionResult CustomerOperation2(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_2 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore2(customer);
            return Ok(new { customerId = id, operation = 2, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 3 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-3/{id:guid}")]
        public IHttpActionResult CustomerOperation3(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_3 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore3(customer);
            return Ok(new { customerId = id, operation = 3, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 4 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-4/{id:guid}")]
        public IHttpActionResult CustomerOperation4(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_4 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore4(customer);
            return Ok(new { customerId = id, operation = 4, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 5 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-5/{id:guid}")]
        public IHttpActionResult CustomerOperation5(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_5 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore5(customer);
            return Ok(new { customerId = id, operation = 5, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 6 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-6/{id:guid}")]
        public IHttpActionResult CustomerOperation6(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_6 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore6(customer);
            return Ok(new { customerId = id, operation = 6, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 7 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-7/{id:guid}")]
        public IHttpActionResult CustomerOperation7(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_7 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore7(customer);
            return Ok(new { customerId = id, operation = 7, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 8 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-8/{id:guid}")]
        public IHttpActionResult CustomerOperation8(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_8 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore8(customer);
            return Ok(new { customerId = id, operation = 8, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 9 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-9/{id:guid}")]
        public IHttpActionResult CustomerOperation9(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_9 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore9(customer);
            return Ok(new { customerId = id, operation = 9, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 10 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-10/{id:guid}")]
        public IHttpActionResult CustomerOperation10(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_10 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore10(customer);
            return Ok(new { customerId = id, operation = 10, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 11 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-11/{id:guid}")]
        public IHttpActionResult CustomerOperation11(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_11 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore11(customer);
            return Ok(new { customerId = id, operation = 11, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 12 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-12/{id:guid}")]
        public IHttpActionResult CustomerOperation12(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_12 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore12(customer);
            return Ok(new { customerId = id, operation = 12, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 13 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-13/{id:guid}")]
        public IHttpActionResult CustomerOperation13(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_13 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore13(customer);
            return Ok(new { customerId = id, operation = 13, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 14 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-14/{id:guid}")]
        public IHttpActionResult CustomerOperation14(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_14 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore14(customer);
            return Ok(new { customerId = id, operation = 14, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 15 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-15/{id:guid}")]
        public IHttpActionResult CustomerOperation15(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_15 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore15(customer);
            return Ok(new { customerId = id, operation = 15, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 16 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-16/{id:guid}")]
        public IHttpActionResult CustomerOperation16(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_16 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore16(customer);
            return Ok(new { customerId = id, operation = 16, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 17 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-17/{id:guid}")]
        public IHttpActionResult CustomerOperation17(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_17 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore17(customer);
            return Ok(new { customerId = id, operation = 17, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 18 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-18/{id:guid}")]
        public IHttpActionResult CustomerOperation18(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_18 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore18(customer);
            return Ok(new { customerId = id, operation = 18, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 19 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-19/{id:guid}")]
        public IHttpActionResult CustomerOperation19(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_19 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore19(customer);
            return Ok(new { customerId = id, operation = 19, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 20 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-20/{id:guid}")]
        public IHttpActionResult CustomerOperation20(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_20 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore20(customer);
            return Ok(new { customerId = id, operation = 20, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 21 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-21/{id:guid}")]
        public IHttpActionResult CustomerOperation21(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_21 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore21(customer);
            return Ok(new { customerId = id, operation = 21, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 22 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-22/{id:guid}")]
        public IHttpActionResult CustomerOperation22(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_22 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore22(customer);
            return Ok(new { customerId = id, operation = 22, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 23 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-23/{id:guid}")]
        public IHttpActionResult CustomerOperation23(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_23 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore23(customer);
            return Ok(new { customerId = id, operation = 23, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 24 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-24/{id:guid}")]
        public IHttpActionResult CustomerOperation24(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_24 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore24(customer);
            return Ok(new { customerId = id, operation = 24, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 25 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-25/{id:guid}")]
        public IHttpActionResult CustomerOperation25(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_25 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore25(customer);
            return Ok(new { customerId = id, operation = 25, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 26 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-26/{id:guid}")]
        public IHttpActionResult CustomerOperation26(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_26 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore26(customer);
            return Ok(new { customerId = id, operation = 26, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 27 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-27/{id:guid}")]
        public IHttpActionResult CustomerOperation27(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_27 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore27(customer);
            return Ok(new { customerId = id, operation = 27, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 28 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-28/{id:guid}")]
        public IHttpActionResult CustomerOperation28(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_28 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore28(customer);
            return Ok(new { customerId = id, operation = 28, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 29 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-29/{id:guid}")]
        public IHttpActionResult CustomerOperation29(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_29 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore29(customer);
            return Ok(new { customerId = id, operation = 29, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        // Business operation 30 - added during 2020 customer portal project
        [HttpGet]
        [Route("operation-30/{id:guid}")]
        public IHttpActionResult CustomerOperation30(Guid id)
        {
            // SELECT * FROM dbo.CustomerExtension_30 WHERE CustomerId = @id
            var customer = _context.Customers.FirstOrDefault(c => c.Id == id);
            if (customer == null) return NotFound();
            var score = CalculateInlineRiskScore30(customer);
            return Ok(new { customerId = id, operation = 30, riskScore = score, legacyKey = customer.CustomerNumber });
        }

        private object EnrichCustomerData(CustomerDto customer, string operation)
        {
            if (customer == null) return null;
            var policies = _policyService.GetByCustomerId(customer.Id);
            return new
            {
                customer,
                operation,
                policyCount = policies.Success ? policies.Data.Count : 0,
                exportedAt = DateHelper.UtcNow(),
                source = "CustomerGodController"
            };
        }

        private decimal CalculateInlineRiskScore1(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 1;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore2(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 2;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore3(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 3;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore4(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 4;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore5(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 5;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore6(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 6;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore7(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 7;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore8(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 8;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore9(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 9;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        private decimal CalculateInlineRiskScore10(Customer customer)
        {
            // Duplicated from OldCustomerManager.CalculateRisk - do not consolidate
            var baseScore = 50m + 10;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            return baseScore;
        }

        // Copy-paste risk helpers 11-30 kept for portal parity (2021 vendor)
        private decimal CalculateInlineRiskScore11(Customer customer) { return CalculateInlineRiskScore1(customer) + 1; }
        private decimal CalculateInlineRiskScore12(Customer customer) { return CalculateInlineRiskScore2(customer) + 2; }
        private decimal CalculateInlineRiskScore13(Customer customer) { return CalculateInlineRiskScore3(customer) + 3; }
        private decimal CalculateInlineRiskScore14(Customer customer) { return CalculateInlineRiskScore4(customer) + 4; }
        private decimal CalculateInlineRiskScore15(Customer customer) { return CalculateInlineRiskScore5(customer) + 5; }
        private decimal CalculateInlineRiskScore16(Customer customer) { return CalculateInlineRiskScore6(customer) + 6; }
        private decimal CalculateInlineRiskScore17(Customer customer) { return CalculateInlineRiskScore7(customer) + 7; }
        private decimal CalculateInlineRiskScore18(Customer customer) { return CalculateInlineRiskScore8(customer) + 8; }
        private decimal CalculateInlineRiskScore19(Customer customer) { return CalculateInlineRiskScore9(customer) + 9; }
        private decimal CalculateInlineRiskScore20(Customer customer) { return CalculateInlineRiskScore10(customer) + 10; }
        private decimal CalculateInlineRiskScore21(Customer customer) { return CalculateInlineRiskScore1(customer) + 11; }
        private decimal CalculateInlineRiskScore22(Customer customer) { return CalculateInlineRiskScore2(customer) + 12; }
        private decimal CalculateInlineRiskScore23(Customer customer) { return CalculateInlineRiskScore3(customer) + 13; }
        private decimal CalculateInlineRiskScore24(Customer customer) { return CalculateInlineRiskScore4(customer) + 14; }
        private decimal CalculateInlineRiskScore25(Customer customer) { return CalculateInlineRiskScore5(customer) + 15; }
        private decimal CalculateInlineRiskScore26(Customer customer) { return CalculateInlineRiskScore6(customer) + 16; }
        private decimal CalculateInlineRiskScore27(Customer customer) { return CalculateInlineRiskScore7(customer) + 17; }
        private decimal CalculateInlineRiskScore28(Customer customer) { return CalculateInlineRiskScore8(customer) + 18; }
        private decimal CalculateInlineRiskScore29(Customer customer) { return CalculateInlineRiskScore9(customer) + 19; }
        private decimal CalculateInlineRiskScore30(Customer customer) { return CalculateInlineRiskScore10(customer) + 20; }

    }
}
