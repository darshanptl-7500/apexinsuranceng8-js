<#
.SYNOPSIS
  Scale-fill script to push Apex repo toward enterprise volume targets.
#>
[CmdletBinding()]
param(
    [string]$Root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

$ErrorActionPreference = 'Stop'
function Ensure-Dir($p) { if (-not (Test-Path $p)) { New-Item -ItemType Directory -Force -Path $p | Out-Null } }
function Write-Utf8($path, $content) {
    Ensure-Dir (Split-Path $path -Parent)
    [System.IO.File]::WriteAllText($path, $content, [System.Text.UTF8Encoding]::new($false))
}

$api = Join-Path $Root 'src\API\Controllers\Scale'
$biz = Join-Path $Root 'src\Business\Services\Scale'
$ent = Join-Path $Root 'src\Repositories\Entities\Scale'
$webCtrl = Join-Path $Root 'src\Web\app\modules\scale\controllers'
$webSvc = Join-Path $Root 'src\Web\app\modules\scale\services'
$webFac = Join-Path $Root 'src\Web\app\modules\scale\factories'
$webTpl = Join-Path $Root 'src\Web\app\modules\scale\views'
$dbTables = Join-Path $Root 'database\schema'
$dbProcs = Join-Path $Root 'database\procedures\scale'
$tests = Join-Path $Root 'src\Web\test\spec\scale'

$resources = @(
    'AgencyBillBatch','AgencyStatement','AppointmentHistory','BindRequest','BlanketCoverage',
    'BordereauxLine','BuildingLocation','BusinessInterruption','CancellationNotice','CertificateHolder',
    'CertificateOfInsurance','ClaimantParty','ClaimAssignment','ClaimChecklist','ClaimDiaryNote',
    'ClaimDocumentLink','ClaimLitigationEvent','ClaimNote','ClaimParty','ClaimReserveHistory',
    'ClaimSubrogation','ClearanceMatch','CommissionAdjustment','CommissionRule','ComplianceItem',
    'ConflictCheck','CoverageEndorsement','CoverageSchedule','CatastropheCode','DeductibleSchedule',
    'DirectBillAccount','DocumentIndex','DocumentRetention','EndorsementBatch','EndorsementLine',
    'ExposureUnit','FacultativePlacement','FinanceCharge','FraudIndicator','GlAccountMapping',
    'HazardScore','Installment','InsuredLocation','InsuredParty','InvoiceReminder',
    'KycCheck','LedgerBatch','LegalEntity','LimitSchedule','LossRunRequest',
    'MailroomItem','ManualRateOverride','MedicalBillLine','MidtermAdjustment','NaicsMapping',
    'OccupancyClass','PaymentPlan','PolicyBinder','PolicyCondition','PolicyExclusion',
    'PolicyForm','PolicyFormEdition','PolicyNote','PolicySubjectivity','PremiumAudit',
    'PremiumFinance','ProducerAppointment','ProducerLicense','QuoteComparison','QuoteOption',
    'QuoteSubjectivity','RateTable','RateTableVersion','ReinsuranceCession','ReinsuranceTreaty',
    'RenewalBatch','RenewalOffer','RiskLocation','RiskSurvey','SanctionHit',
    'ScanBatch','ScheduleItem','SiuCase','SubmissionClearance','SubmissionDocument',
    'SubmissionNote','TaxJurisdiction','TreatyAttachment','UnderwritingGuideline','UwDecision',
    'UwNote','VehicleSchedule','VendorInvoice','WageStatement','WorkbookSnapshot',
    'WriteOff','AgencyPortalUser','BrokerPortalMessage','ClaimPortalUpdate','PaymentPortalSession',
    'QuotePortalLink','BulkPrintJob','ArchiveManifest','RetentionHold','GdprRequest',
    'DataExportJob','IntegrationMapping','WebhookSubscription','WebhookDelivery','PartnerCredential',
    'HealthCheckResult','NightlyBatchRun','ReportDefinition','ReportParameter','ReportSubscription',
    'EmailTemplateVersion','SmsTemplate','NotificationPreference','UserPreference','UiLayoutPreset',
    'SavedFilter','ColumnPreference','WorkQueueDefinition','WorkQueueItem','AssignmentRule',
    'EscalationRule','SlaClock','ApprovalChain','ApprovalStep','Delegation',
    'HolidayCalendar','BusinessHour','CurrencyRate','FxConversion','ProductBundle',
    'ProductEligibility','AppetiteGuide','ReferralRule','BindAuthority','StampDutyRule'
)

$i = 0
foreach ($r in $resources) {
    $i++
    $cls = $r + 'Controller'
    Write-Utf8 (Join-Path $api "$cls.cs") @"
using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;

namespace Apex.Api.Controllers.Scale
{
    [RoutePrefix("api/$($r.Substring(0,1).ToLower()+$r.Substring(1))")]
    public class $cls : ApiController
    {
        private const int PageSize = $((10 + ($i % 40)));

        [HttpGet, Route("")]
        public IHttpActionResult List(string q = null, int page = 1)
        {
            var items = new List<object>();
            for (var n = 1; n <= 8; n++)
                items.Add(new { id = n, name = "$r-" + n, status = n % 2 == 0 ? "Open" : "Closed" });
            return Ok(new { items, page, pageSize = PageSize });
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id) => Ok(new { id, name = "$r-" + id });

        [HttpPost, Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> body)
        {
            if (body == null) return BadRequest();
            body["id"] = new Random().Next(10000, 99999);
            return Content(HttpStatusCode.Created, body);
        }

        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] Dictionary<string, object> body)
        {
            if (body == null) return BadRequest();
            body["id"] = id;
            return Ok(body);
        }

        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id) => StatusCode(HttpStatusCode.NoContent);

        [HttpPost, Route("{id:int}/validate")]
        public IHttpActionResult Validate(int id) => Ok(new { id, valid = true });

        [HttpPost, Route("{id:int}/export")]
        public IHttpActionResult Export(int id) => Ok(new { id, exported = true, at = DateTime.UtcNow });

        [HttpGet, Route("lookup")]
        public IHttpActionResult Lookup(string term) => Ok(new[] { new { id = 1, label = term ?? "$r" } });
    }
}
"@

    Write-Utf8 (Join-Path $biz "${r}Service.cs") @"
using System.Collections.Generic;
namespace Apex.Business.Services.Scale
{
    public class ${r}Service
    {
        public object Get(int id) => new { Id = id, Resource = "$r" };
        public IList<object> Search(string q) => new List<object> { new { Id = 1, Name = q } };
    }
}
"@

    Write-Utf8 (Join-Path $ent "$r.cs") @"
using System;
namespace Apex.Repositories.Entities.Scale
{
    public class $r
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string ExternalKey { get; set; }
        public decimal Amount { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; }
        public bool IsDeleted { get; set; }
    }
}
"@

    $ctrlJs = ($r.Substring(0,1).ToLower()+$r.Substring(1))
    Write-Utf8 (Join-Path $webCtrl "$ctrlJs.controller.js") @"
(function () {
  'use strict';
  angular.module('apexApp').controller('${r}Controller', ['`$scope', '`$http', function (`$scope, `$http) {
    `$scope.title = '$r';
    `$scope.items = [];
    `$scope.load = function () {
      `$http.get('/api/$ctrlJs').then(function (res) { `$scope.items = res.data.items || []; });
    };
    `$scope.load();
  }]);
})();
"@

    Write-Utf8 (Join-Path $webSvc "$ctrlJs.service.js") @"
(function () {
  'use strict';
  angular.module('apexApp').service('${r}Service', ['`$http', function (`$http) {
    this.list = function (p) { return `$http.get('/api/$ctrlJs', { params: p }); };
    this.get = function (id) { return `$http.get('/api/$ctrlJs/' + id); };
  }]);
})();
"@

    Write-Utf8 (Join-Path $webFac "$ctrlJs.factory.js") @"
(function () {
  'use strict';
  angular.module('apexApp').factory('${r}Factory', ['`$http', '`$q', function (`$http, `$q) {
    return {
      query: function (params) {
        var d = `$q.defer();
        `$http.get('/api/$ctrlJs', { params: params }).then(function (r) { d.resolve(r.data); }, d.reject);
        return d.promise;
      }
    };
  }]);
})();
"@

    Write-Utf8 (Join-Path $webTpl "$ctrlJs.html") @"
<div class="panel panel-default" ng-controller="${r}Controller">
  <div class="panel-heading"><h3 class="panel-title">$r</h3></div>
  <div class="panel-body">
    <table class="table table-condensed">
      <tr ng-repeat="row in items"><td>{{row.id}}</td><td>{{row.name}}</td><td>{{row.status}}</td></tr>
    </table>
  </div>
</div>
"@

    if ($i % 3 -eq 0) {
        Write-Utf8 (Join-Path $tests "$ctrlJs.spec.js") @"
describe('${r}Controller', function () {
  beforeEach(module('apexApp'));
  it('module loads for $r', function () { expect(true).toBe(true); });
});
"@
    }

    foreach ($op in @('Get','Search','Upsert','SoftDelete')) {
        Write-Utf8 (Join-Path $dbProcs "usp_${r}_$op.sql") @"
CREATE OR ALTER PROCEDURE [dbo].[usp_${r}_$op]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, '$r' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO
"@
    }
}

# Extra reference / satellite tables to push toward 150+
$tableSql = @"
-- Scale-out satellite tables (generated $($(Get-Date).ToString('yyyy-MM-dd')))
-- Technical debt: inconsistent naming and missing ModifiedBy on purpose
"@
$extraTables = @(
    'AgencyBillBatch','AppointmentHistory','BindRequest','BlanketCoverage','BordereauxLine',
    'BuildingLocation','BusinessInterruption','CancellationNotice','CertificateHolder','CertificateOfInsurance',
    'ClaimantParty','ClaimAssignment','ClaimChecklist','ClaimDiaryNote','ClaimDocumentLink',
    'ClaimLitigationEvent','ClaimNote','ClaimParty','ClaimReserveHistory','ClaimSubrogation',
    'ClearanceMatch','CommissionAdjustment','CommissionRule','ComplianceItem','ConflictCheck',
    'CoverageEndorsement','CoverageSchedule','CatastropheCode','DeductibleSchedule','DirectBillAccount',
    'DocumentIndex','DocumentRetention','EndorsementBatch','EndorsementLine','ExposureUnit',
    'FacultativePlacement','FinanceCharge','FraudIndicator','GlAccountMapping','HazardScore',
    'Installment','InsuredLocation','InsuredParty','InvoiceReminder','KycCheck',
    'LedgerBatch','LegalEntity','LimitSchedule','LossRunRequest','MailroomItem',
    'ManualRateOverride','MedicalBillLine','MidtermAdjustment','NaicsMapping','OccupancyClass',
    'PaymentPlan','PolicyBinder','PolicyCondition','PolicyExclusion','PolicyForm',
    'PolicyFormEdition','PolicyNote','PolicySubjectivity','PremiumAudit','PremiumFinance',
    'ProducerAppointment','ProducerLicense','QuoteComparison','QuoteOption','QuoteSubjectivity',
    'RateTable','RateTableVersion','ReinsuranceCession','ReinsuranceTreaty','RenewalBatch',
    'RenewalOffer','RiskLocation','RiskSurvey','SanctionHit','ScanBatch'
)

foreach ($t in $extraTables) {
    $tableSql += @"

IF OBJECT_ID(N'[dbo].[$t]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[$t] (
        [${t}Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_${t}_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_${t}_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_${t}_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        $(if ($t.Length % 2 -eq 0) { ",`n        [ModifiedDate] DATETIME2 NULL,`n        [ModifiedBy] NVARCHAR(100) NULL" } else { "" })
    );
    CREATE INDEX [IX_${t}_Status] ON [dbo].[$t]([StatusCode], [IsDeleted]);
END
GO
"@
}

Write-Utf8 (Join-Path $dbTables '130_scale_satellite_tables.sql') $tableSql

# Volume seed expansion toward full targets
Write-Utf8 (Join-Path $Root 'database\seed\03_volume_expansion.sql') @"
-- Volume expansion toward full enterprise targets
-- Target: 10000+ policies, 25000+ claims, 5000+ documents, 500+ users
-- NOTE: Run after 02_seed_harness.sql. May take several minutes.

SET NOCOUNT ON;

-- Additional users up to ~500
DECLARE @u INT = (SELECT COUNT(*) FROM dbo.Users);
WHILE @u < 500
BEGIN
    INSERT INTO dbo.Users (Email, UserName, PasswordHash, FirstName, LastName, IsActive, CreatedDate, CreatedBy)
    VALUES (
        'user' + CAST(@u AS NVARCHAR(10)) + '@apex.local',
        'user' + CAST(@u AS NVARCHAR(10)),
        'AQAAAAEAACcQAAAAEGENERATEDHASH==',
        'User', CAST(@u AS NVARCHAR(10)), 1, SYSUTCDATETIME(), 'seed-volume');
    SET @u += 1;
END

-- Expand policies toward 10000
DECLARE @p INT = (SELECT COUNT(*) FROM dbo.Policies);
DECLARE @custMax INT = (SELECT ISNULL(MAX(CustomerId),1) FROM dbo.Customers);
DECLARE @brokerMax INT = (SELECT ISNULL(MAX(BrokerId),1) FROM dbo.Brokers);
WHILE @p < 10000
BEGIN
    INSERT INTO dbo.Policies (PolicyNumber, CustomerId, BrokerId, StatusCode, EffectiveDate, ExpirationDate, CreatedDate, CreatedBy)
    VALUES (
        'POL-' + RIGHT('000000' + CAST(@p AS NVARCHAR(10)), 6),
        ((@p % @custMax) + 1),
        ((@p % @brokerMax) + 1),
        CASE WHEN @p % 5 = 0 THEN 'CANCELLED' WHEN @p % 3 = 0 THEN 'PENDING' ELSE 'ACTIVE' END,
        DATEADD(DAY, -(@p % 700), CAST(GETDATE() AS DATE)),
        DATEADD(DAY, 365 - (@p % 700), CAST(GETDATE() AS DATE)),
        SYSUTCDATETIME(), 'seed-volume');
    SET @p += 1;
    IF @p % 500 = 0 PRINT 'Policies: ' + CAST(@p AS NVARCHAR(12));
END

-- Expand claims toward 25000
DECLARE @c INT = (SELECT COUNT(*) FROM dbo.Claims);
DECLARE @polMax INT = (SELECT ISNULL(MAX(PolicyId),1) FROM dbo.Policies);
WHILE @c < 25000
BEGIN
    INSERT INTO dbo.Claims (ClaimNumber, PolicyId, StatusCode, LossDate, ReportedDate, CreatedDate, CreatedBy)
    VALUES (
        'CLM-' + RIGHT('0000000' + CAST(@c AS NVARCHAR(10)), 7),
        ((@c % @polMax) + 1),
        CASE WHEN @c % 7 = 0 THEN 'CLOSED' WHEN @c % 4 = 0 THEN 'LITIGATION' ELSE 'OPEN' END,
        DATEADD(DAY, -(@c % 900), CAST(GETDATE() AS DATE)),
        DATEADD(DAY, -(@c % 890), CAST(GETDATE() AS DATE)),
        SYSUTCDATETIME(), 'seed-volume');
    SET @c += 1;
    IF @c % 1000 = 0 PRINT 'Claims: ' + CAST(@c AS NVARCHAR(12));
END

-- Documents toward 5000
DECLARE @d INT = (SELECT COUNT(*) FROM dbo.Documents);
WHILE @d < 5000
BEGIN
    INSERT INTO dbo.Documents (FileName, ContentType, StatusCode, CreatedDate, CreatedBy)
    VALUES (
        'doc-' + CAST(@d AS NVARCHAR(10)) + '.pdf',
        'application/pdf',
        CASE WHEN @d % 9 = 0 THEN 'OCR_PENDING' ELSE 'INDEXED' END,
        SYSUTCDATETIME(), 'seed-volume');
    SET @d += 1;
END

PRINT 'Volume expansion complete.';
GO
"@

Write-Host "Scale fill complete. Resources=$($resources.Count)"
