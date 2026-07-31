<#
.SYNOPSIS
  Apex Commercial Insurance Platform - bulk brownfield module generator.
  Emits AngularJS controllers/services/directives/filters/templates and
  Web API controllers/DTOs/services/entities/SPs with style variance profiles.
#>
[CmdletBinding()]
param(
    [ValidateSet('all','phase2','phase3','phase4','phase5','phase6','fill')]
    [string]$Phase = 'all',
    [string]$Root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

$ErrorActionPreference = 'Stop'
$web = Join-Path $Root 'src\Web\app'
$api = Join-Path $Root 'src\API'
$biz = Join-Path $Root 'src\Business'
$repo = Join-Path $Root 'src\Repositories'
$dbProcs = Join-Path $Root 'database\procedures'
$tests = Join-Path $Root 'src\Web\test\spec'
$inventoryPath = Join-Path $Root '.work\generation-inventory.json'

function Ensure-Dir([string]$p) {
    if (-not (Test-Path $p)) { New-Item -ItemType Directory -Force -Path $p | Out-Null }
}

function Write-Utf8([string]$path, [string]$content) {
    Ensure-Dir (Split-Path $path -Parent)
    [System.IO.File]::WriteAllText($path, $content, [System.Text.UTF8Encoding]::new($false))
}

$styles = @('team-2016','vendor-2019','rewrite-2022')
function Pick-Style([int]$i) { $styles[$i % $styles.Length] }

function Get-Todo([int]$i, [string]$area) {
    $years = @(2016,2017,2018,2019,2020,2021,2022,2023)
    $y = $years[$i % $years.Length]
    $kinds = @(
        "// TODO ($y): refactor $area when we have time",
        "// FIXME ($y): vendor hotfix - do not remove without QA signoff",
        "// HACK ($y): copied from legacy VB6 port - still works",
        "// NOTE ($y): business asked for this overnight - revisit",
        "// DEPRECATED ($y): use new service when UW rewrite lands"
    )
    $kinds[$i % $kinds.Length]
}

# Module definitions: name, screens, apiResources, phase
$modules = @(
    # Phase 2
    @{ Name='auth'; Phase=2; Screens=@('login','forgotPassword','resetPassword','mfa','sessionTimeout','changePassword'); Api=@('sessions','passwordResets','mfa','tokens'); StyleBias='team-2016' }
    @{ Name='dashboard'; Phase=2; Screens=@('executive','underwriter','claims','broker','workQueue','kpiTiles','alerts'); Api=@('dashboard','kpis','workqueue'); StyleBias='rewrite-2022' }
    @{ Name='customers'; Phase=2; Screens=@('search','list','details','contacts','addresses','communications','notes','merge','import'); Api=@('customers','customerContacts','customerAddresses','customerNotes'); StyleBias='vendor-2019' }
    @{ Name='brokers'; Phase=2; Screens=@('search','list','details','commissions','agreements','territories','producers','statements'); Api=@('brokers','brokerCommissions','brokerAgreements'); StyleBias='team-2016' }
    # Phase 3
    @{ Name='policies'; Phase=3; Screens=@('search','list','details','create','issuance','renewals','endorsements','cancellations','coverage','premium','versions','documents'); Api=@('policies','policyVersions','policyCoverages','renewals','endorsements','cancellations'); StyleBias='vendor-2019' }
    @{ Name='underwriting'; Phase=3; Screens=@('queue','submission','riskAssessment','referral','approval','guidelines','appetite','binders'); Api=@('submissions','referrals','uwApprovals','appetite'); StyleBias='rewrite-2022' }
    @{ Name='quotes'; Phase=3; Screens=@('list','details','create','compare','bind','expire','revise','ratingWorksheet'); Api=@('quotes','quoteLines','quoteVersions'); StyleBias='team-2016' }
    @{ Name='risk'; Phase=3; Screens=@('assessment','scorecard','hazards','locations','exposures','mitigation'); Api=@('risks','riskAssessments','exposures'); StyleBias='vendor-2019' }
    @{ Name='rating'; Phase=3; Screens=@('worksheet','factors','manual','overrides','history'); Api=@('rating','ratingFactors','premiumCalc'); StyleBias='team-2016' }
    # Phase 4
    @{ Name='claims'; Phase=4; Screens=@('search','list','details','fnol','reserves','payments','recoveries','litigation','fraud','diary','parties','notes'); Api=@('claims','fnol','reserves','claimPayments','recoveries','litigation','fraudReviews'); StyleBias='vendor-2019' }
    @{ Name='billing'; Phase=4; Screens=@('invoices','invoiceDetails','payments','refunds','aging','schedules','statements','writeoffs'); Api=@('invoices','payments','refunds','billingSchedules'); StyleBias='team-2016' }
    @{ Name='finance'; Phase=4; Screens=@('ledger','reconciliation','glExport','premiumReceivable','bordereaux'); Api=@('ledger','financeExports','bordereaux'); StyleBias='rewrite-2022' }
    # Phase 5
    @{ Name='documents'; Phase=5; Screens=@('library','upload','preview','metadata','versions','bulkUpload','ocrQueue','download'); Api=@('documents','documentVersions','ocrJobs'); StyleBias='vendor-2019' }
    @{ Name='workflow'; Phase=5; Screens=@('taskQueue','assignments','approvals','escalations','slaMonitor','definitions','designer'); Api=@('workflowTasks','workflowAssignments','escalations','sla'); StyleBias='rewrite-2022' }
    @{ Name='reports'; Phase=5; Screens=@('catalog','operational','claims','premium','audit','viewer','scheduled','export'); Api=@('reports','reportSchedules','reportExports'); StyleBias='team-2016' }
    @{ Name='notifications'; Phase=5; Screens=@('center','emailTemplates','sms','preferences','history'); Api=@('notifications','emailQueue','smsQueue','templates'); StyleBias='vendor-2019' }
    # Phase 6
    @{ Name='admin'; Phase=6; Screens=@('users','roles','permissions','featureFlags','systemSettings','emailTemplates','referenceData'); Api=@('users','roles','permissions','featureFlags','systemSettings'); StyleBias='rewrite-2022' }
    @{ Name='audit'; Phase=6; Screens=@('viewer','loginHistory','apiLogs','changeLog','compliance'); Api=@('auditLogs','loginHistory','apiLogs'); StyleBias='team-2016' }
    @{ Name='search'; Phase=6; Screens=@('global','advanced','savedSearches','results'); Api=@('search','savedSearches'); StyleBias='vendor-2019' }
    @{ Name='referenceData'; Phase=6; Screens=@('list','items','import','export'); Api=@('referenceData','referenceDataItems'); StyleBias='team-2016' }
    @{ Name='integrations'; Phase=6; Screens=@('partners','webhooks','jobs','health','mappings'); Api=@('integrations','webhooks','integrationJobs'); StyleBias='rewrite-2022' }
)

# Extra filler screens/controllers to hit volume targets
$fillerAreas = @(
    'policyBinder','certificateIssuance','lossRun','endorsementBatch','midtermAdjustment',
    'claimSubrogation','medicalBill','legalHold','siuCase','catastropheEvent',
    'premiumAudit','installmentPlan','agencyBill','directBill','commissionStatement',
    'bordereauxImport','reinsuranceCession','treatyAttachment','facultativePlacement',
    'complianceChecklist','sanctionsScreen','kycReview','gdprRequest','retentionPolicy',
    'batchPrint','mailroom','scanQueue','indexQueue','archiveJob',
    'uwWorkbench','clearanceCheck','duplicateDetection','conflictOfInterest','producerAppointment',
    'agencyOnboarding','brokerPortalHome','quotePortal','paymentPortal','claimPortal'
)

function Emit-AngularController($mod, $screen, $idx, $style) {
    $ctrlName = ($mod.Name.substring(0,1).ToUpper() + $mod.Name.substring(1)) + ($screen.substring(0,1).ToUpper() + $screen.substring(1)) + 'Controller'
    $file = Join-Path $web "modules\$($mod.Name)\controllers\$($screen).controller.js"
    $todo = Get-Todo $idx $screen
    if ($style -eq 'rewrite-2022' -or ($idx % 3 -eq 0)) {
        $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').controller('$ctrlName', $ctrlName);
    $ctrlName.`$inject = ['`$scope', '`$state', '`$stateParams', '`$q', '`$timeout', 'apiService', 'sessionService', 'APP_CONSTANTS'];
    function $ctrlName(`$scope, `$state, `$stateParams, `$q, `$timeout, apiService, sessionService, APP_CONSTANTS) {
        var vm = this;
        vm.title = '$($mod.Name) / $screen';
        vm.loading = false;
        vm.items = [];
        vm.filters = { page: 1, pageSize: 25, q: '' };
        vm.error = null;

        vm.load = function () {
            vm.loading = true;
            // nested promise chain - known debt
            apiService.get('/api/$($mod.Api[0])', vm.filters)
                .then(function (resp) {
                    return `$timeout(function () { return resp; }, 10);
                })
                .then(function (resp) {
                    vm.items = (resp && resp.data) ? resp.data : resp;
                    if (!angular.isArray(vm.items) && resp && resp.items) {
                        vm.items = resp.items;
                    }
                })
                .catch(function (err) {
                    vm.error = (err && err.message) || 'Unable to load $screen';
                    if (window.ACIP_GLOBAL) { ACIP_GLOBAL.lastError = err; }
                })
                .finally(function () { vm.loading = false; });
        };

        vm.refresh = function () { vm.load(); };
        vm.open = function (id) { `$state.go('$($mod.Name).details', { id: id }); };
        vm.init = function () { vm.load(); };
        vm.init();
    }
})();
"@
    } else {
        $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').controller('$ctrlName', ['`$scope', '`$http', '`$rootScope', '`$q', '`$location', function (`$scope, `$http, `$rootScope, `$q, `$location) {
        `$scope.loading = false;
        `$scope.rows = [];
        `$scope.searchText = '';
        `$scope.page = 1;
        // magic number from 2018 rating worksheet port
        `$scope.maxRows = 500;
        `$scope.statusFilter = 'ALL';

        `$scope.`$watch('searchText', function (n, o) {
            if (n !== o) { `$scope.page = 1; `$scope.fetch(); }
        });

        `$scope.fetch = function () {
            `$scope.loading = true;
            var url = '/api/$($mod.Api[0])?q=' + encodeURIComponent(`$scope.searchText || '') + '&page=' + `$scope.page;
            `$http.get(url).then(function (r) {
                `$scope.rows = r.data.items || r.data || [];
                `$rootScope.`$broadcast('$($mod.Name):loaded', `$scope.rows.length);
            }, function (e) {
                `$scope.err = e;
                // callback hell leftover
                `$http.get('/api/auditLogs', { params: { source: '$screen' } }).then(angular.noop, angular.noop);
            })['finally'](function () { `$scope.loading = false; });
        };

        `$scope.go = function (id) { `$location.path('/$($mod.Name)/' + id); };
        `$scope.fetch();
    }]);
})();
"@
    }
    Write-Utf8 $file $body
    return $file
}

function Emit-AngularService($mod, $svc, $idx, $style) {
    $name = $svc + 'Service'
    $file = Join-Path $web "modules\$($mod.Name)\services\$($svc).service.js"
    $todo = Get-Todo $idx $svc
    $factoryStyle = ($style -eq 'team-2016' -or $idx % 2 -eq 1)
    if ($factoryStyle) {
        $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').factory('$name', ['`$http', '`$q', 'APP_CONSTANTS', function (`$http, `$q, APP_CONSTANTS) {
        var base = (APP_CONSTANTS.apiBase || '/api') + '/$($mod.Api[0])';
        var cache = {};
        return {
            getAll: function (params) {
                return `$http.get(base, { params: params || {} }).then(function (r) { return r.data; });
            },
            getById: function (id) {
                if (cache[id]) { return `$q.when(cache[id]); }
                return `$http.get(base + '/' + id).then(function (r) { cache[id] = r.data; return r.data; });
            },
            save: function (model) {
                if (model && model.id) {
                    return `$http.put(base + '/' + model.id, model).then(function (r) { return r.data; });
                }
                return `$http.post(base, model).then(function (r) { return r.data; });
            },
            remove: function (id) {
                return `$http.delete(base + '/' + id);
            },
            // duplicate of getAll - left for callers that used old name
            list: function (p) { return this.getAll(p); },
            FetchAll: function (p) { return this.getAll(p); }
        };
    }]);
})();
"@
    } else {
        $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').service('$name', function (`$http, `$q) {
        this._base = '/api/$($mod.Api[0])';
        this.query = function (opts) {
            var d = `$q.defer();
            `$http.get(this._base, { params: opts }).success(function (data) { d.resolve(data); }).error(function (e) { d.reject(e); });
            return d.promise;
        };
        this.get = function (id) { return `$http.get(this._base + '/' + id).then(function (r) { return r.data; }); };
        this.create = function (m) { return `$http.post(this._base, m).then(function (r) { return r.data; }); };
        this.update = function (id, m) { return `$http.put(this._base + '/' + id, m).then(function (r) { return r.data; }); };
    });
})();
"@
    }
    Write-Utf8 $file $body
    return $file
}

function Emit-AngularTemplate($mod, $screen) {
    $file = Join-Path $web "modules\$($mod.Name)\views\$screen.html"
    $title = "$($mod.Name) - $screen"
    $body = @"
<div class="panel panel-default acip-panel" ng-controller="$(($mod.Name.substring(0,1).ToUpper()+$mod.Name.substring(1))+($screen.substring(0,1).ToUpper()+$screen.substring(1))+'Controller') as vm">
  <div class="panel-heading">
    <h3 class="panel-title">$title <span class="badge" ng-if="vm.items">{{vm.items.length || rows.length}}</span></h3>
  </div>
  <div class="panel-body">
    <div class="row" style="margin-bottom:12px;">
      <div class="col-sm-6">
        <div class="input-group">
          <input type="text" class="form-control" placeholder="Search..." ng-model="vm.filters.q || searchText" />
          <span class="input-group-btn">
            <button class="btn btn-primary" type="button" ng-click="vm.refresh ? vm.refresh() : fetch()">Search</button>
          </span>
        </div>
      </div>
      <div class="col-sm-6 text-right">
        <button class="btn btn-default" ng-click="vm.refresh ? vm.refresh() : fetch()"><i class="glyphicon glyphicon-refresh"></i></button>
      </div>
    </div>
    <div acip-loading="vm.loading || loading"></div>
    <div class="alert alert-danger" ng-if="vm.error || err">{{vm.error || err.message || err}}</div>
    <div class="table-responsive">
      <table class="table table-striped table-condensed table-hover">
        <thead>
          <tr>
            <th>ID</th>
            <th>Name / Number</th>
            <th>Status</th>
            <th>Updated</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr ng-repeat="row in vm.items || rows | filter: (vm.filters.q || searchText) | limitTo: (vm.filters.pageSize || 25)">
            <td>{{row.id || row.Id}}</td>
            <td>{{row.name || row.Name || row.number || row.Number || row.title}}</td>
            <td><span class="label label-default">{{row.status || row.Status || 'N/A' | uppercase}}</span></td>
            <td>{{row.modifiedDate || row.ModifiedDate || row.updatedAt | date:'yyyy-MM-dd'}}</td>
            <td><a href="" ng-click="vm.open ? vm.open(row.id || row.Id) : go(row.id || row.Id)">Open</a></td>
          </tr>
        </tbody>
      </table>
    </div>
    <!-- FIXME (2019): pagination component never finished - using limitTo -->
    <p class="text-muted small">Module: $($mod.Name) / $screen</p>
  </div>
</div>
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-Directive($name, $idx) {
    $file = Join-Path $web "shared\directives\$name.directive.js"
    $todo = Get-Todo $idx $name
    $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').directive('$name', function () {
        return {
            restrict: 'EA',
            scope: { model: '=', options: '=?' },
            template: '<div class="acip-dir-$name">{{model}}</div>',
            link: function (scope, el) {
                if (window.jQuery) {
                    jQuery(el).addClass('acip-bound');
                }
            }
        };
    });
})();
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-Filter($name, $idx) {
    $file = Join-Path $web "shared\filters\$name.filter.js"
    $body = @"
(function () {
    'use strict';
    angular.module('apexApp').filter('$name', function () {
        return function (input) {
            if (input === null || angular.isUndefined(input)) { return ''; }
            return input;
        };
    });
})();
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-ApiController($resource, $idx, $phase) {
    $className = ($resource.Substring(0,1).ToUpper() + $resource.Substring(1)) + 'Controller'
    if (-not $className.EndsWith('sController') -and -not $className.EndsWith('Controller')) {
        $className = $className
    }
    $file = Join-Path $api "Controllers\Generated\$className.cs"
    $todo = Get-Todo $idx $resource
    $route = $resource
    $body = @"
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Http;
using Apex.Common.Constants;

namespace Apex.Api.Controllers.Generated
{
    /// <summary>
    /// Generated/legacy Web API controller for $resource.
    /// </summary>
    [RoutePrefix("api/$route")]
    public class $className : BaseApiController
    {
        // magic page size - different teams used different defaults
        private const int DefaultPageSize = $((25 + ($idx % 5) * 5));

        $todo
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll(string q = null, int page = 1, int pageSize = 0)
        {
            if (pageSize <= 0) pageSize = DefaultPageSize;
            if (page < 1) page = 1;

            // TODO: wire to $($resource)Service - currently returns stub payload for discovery
            var items = new List<object>();
            for (var i = 1; i <= Math.Min(pageSize, 15); i++)
            {
                items.Add(new
                {
                    id = i + ((page - 1) * pageSize),
                    name = "$resource-" + (i + ((page - 1) * pageSize)),
                    status = (i % 3 == 0) ? "Active" : "Pending",
                    modifiedDate = DateTime.UtcNow.AddDays(-i)
                });
            }

            return Ok(new { items, page, pageSize, total = 250 + ($idx * 3) });
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest(AppConstants.InvalidIdMessage ?? "Invalid id");
            return Ok(new { id, name = "$resource-" + id, status = "Active", modifiedDate = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Body required");
            // business logic in controller - known debt
            model["id"] = new Random().Next(1000, 999999);
            model["createdDate"] = DateTime.UtcNow.ToString("o");
            return Content(HttpStatusCode.Created, model);
        }

        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Body required");
            model["id"] = id;
            model["modifiedDate"] = DateTime.UtcNow.ToString("o");
            return Ok(model);
        }

        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            return StatusCode(HttpStatusCode.NoContent);
        }

        [HttpPost]
        [Route("{id:int}/actions/{actionName}")]
        public IHttpActionResult RunAction(int id, string actionName, [FromBody] Dictionary<string, object> payload)
        {
            // catch-all action endpoint added during 2020 sprint - overused
            return Ok(new { id, action = actionName, accepted = true, at = DateTime.UtcNow });
        }
    }
}
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-BusinessService($resource, $idx) {
    $className = ($resource.Substring(0,1).ToUpper() + $resource.Substring(1)) + 'Service'
    $file = Join-Path $biz "Services\Generated\$className.cs"
    $todo = Get-Todo $idx $resource
    $body = @"
using System;
using System.Collections.Generic;
using Apex.Common.Results;

namespace Apex.Business.Services.Generated
{
    public interface I$className
    {
        Result<object> Get(int id);
        Result<IList<object>> Search(string q, int page, int pageSize);
    }

    public class $className : I$className
    {
        $todo
        public Result<object> Get(int id)
        {
            if (id <= 0) return Result<object>.Fail("Invalid id");
            return Result<object>.Ok(new { Id = id, Resource = "$resource" });
        }

        public Result<IList<object>> Search(string q, int page, int pageSize)
        {
            var list = new List<object>();
            for (var i = 0; i < Math.Min(pageSize, 10); i++)
                list.Add(new { Id = i + 1, Name = "$resource-" + (i + 1), Query = q });
            return Result<IList<object>>.Ok(list);
        }

        // Duplicate helper left from merge conflict 2019
        public object FetchCustLegacy(int id) { return Get(id).Value; }
    }
}
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-Dto($resource, $idx) {
    $className = ($resource.Substring(0,1).ToUpper() + $resource.Substring(1)) + 'Dto'
    $file = Join-Path $biz "DTOs\Generated\$className.cs"
    $body = @"
using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs.Generated
{
    public class $className : BaseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string Number { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string CreatedBy { get; set; }
        // inconsistent: some DTOs use string status codes, some enums
        public int StatusCode { get; set; }
        public decimal Amount { get; set; }
        public string ExternalRef { get; set; }
    }
}
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-StoredProc($resource, $op, $idx) {
    $name = "usp_$($resource)_$op"
    $file = Join-Path $dbProcs "generated\$name.sql"
    $body = @"
-- =============================================
-- Author:      ACIP Generated / Team variance
-- Create date: 201$((6 + ($idx % 8)))
-- Description: $op for $resource
-- =============================================
CREATE OR ALTER PROCEDURE [dbo].[$name]
    @Id INT = NULL,
    @Search NVARCHAR(200) = NULL,
    @Page INT = 1,
    @PageSize INT = 25,
    @Status NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- TODO: replace stub with real domain logic
    IF @Page < 1 SET @Page = 1;
    IF @PageSize < 1 SET @PageSize = 25;

    SELECT TOP (@PageSize)
        @Id AS Id,
        @Search AS Search,
        @Status AS Status,
        GETUTCDATE() AS GeneratedAt;
END
GO
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-UnitTest($mod, $screen, $idx) {
    $file = Join-Path $tests "modules\$($mod.Name)\$screen.spec.js"
    $ctrl = ($mod.Name.substring(0,1).ToUpper() + $mod.Name.substring(1)) + ($screen.substring(0,1).ToUpper() + $screen.substring(1)) + 'Controller'
    $body = @"
describe('$ctrl', function () {
    beforeEach(module('apexApp'));
    it('should be defined module wiring for $screen', function () {
        expect(true).toBe(true);
    });
    it('placeholder assertion $idx', function () {
        expect('$(($mod.Name))').toContain('$(($mod.Name.Substring(0,1)))');
    });
});
"@
    Write-Utf8 $file $body
    return $file
}

function Emit-FillerController($area, $idx) {
    $modName = 'legacy'
    Ensure-Dir (Join-Path $web "modules\$modName\controllers")
    $file = Join-Path $web "modules\$modName\controllers\$area.controller.js"
    $todo = Get-Todo $idx $area
    $ctrl = ($area.Substring(0,1).ToUpper() + $area.Substring(1)) + 'Controller'
    $body = @"
(function () {
    'use strict';
    $todo
    angular.module('apexApp').controller('$ctrl', ['`$scope', '`$http', function (`$scope, `$http) {
        `$scope.title = '$area';
        `$scope.items = [];
        `$scope.load = function () {
            `$http.get('/api/$area').then(function (r) { `$scope.items = r.data.items || r.data || []; });
        };
        `$scope.load();
    }]);
})();
"@
    Write-Utf8 $file $body
    # also service + template + api
    Emit-AngularService @{ Name=$modName; Api=@($area) } $area $idx (Pick-Style $idx) | Out-Null
    $t = Join-Path $web "modules\$modName\views\$area.html"
    Write-Utf8 $t "<div ng-controller='$ctrl'><h3>$area</h3><div ng-repeat='i in items'>{{i}}</div></div>"
    Emit-ApiController $area $idx 6 | Out-Null
    Emit-StoredProc $area 'Get' $idx | Out-Null
    Emit-StoredProc $area 'Search' $idx | Out-Null
    Emit-StoredProc $area 'Save' $idx | Out-Null
    return $file
}

# ---- main ----
Ensure-Dir (Join-Path $Root '.work')
$stats = [ordered]@{ controllers=0; services=0; templates=0; directives=0; filters=0; apiControllers=0; businessServices=0; dtos=0; procs=0; tests=0; files=@() }

$phaseFilter = switch ($Phase) {
    'phase2' { 2 }
    'phase3' { 3 }
    'phase4' { 4 }
    'phase5' { 5 }
    'phase6' { 6 }
    default { $null }
}

$idx = 0
foreach ($mod in $modules) {
    if ($null -ne $phaseFilter -and $mod.Phase -ne $phaseFilter -and $Phase -ne 'all' -and $Phase -ne 'fill') { continue }
    if ($Phase -eq 'fill') { continue }

    $style = $mod.StyleBias
    foreach ($screen in $mod.Screens) {
        $idx++
        Emit-AngularController $mod $screen $idx $style | Out-Null
        Emit-AngularTemplate $mod $screen | Out-Null
        $stats.controllers++
        $stats.templates++
        if ($idx % 2 -eq 0) {
            Emit-UnitTest $mod $screen $idx | Out-Null
            $stats.tests++
        }
    }
    foreach ($apiRes in $mod.Api) {
        $idx++
        Emit-AngularService $mod $apiRes $idx $style | Out-Null
        Emit-ApiController $apiRes $idx $mod.Phase | Out-Null
        Emit-BusinessService $apiRes $idx | Out-Null
        Emit-Dto $apiRes $idx | Out-Null
        $stats.services++
        $stats.apiControllers++
        $stats.businessServices++
        $stats.dtos++
        foreach ($op in @('Get','Search','Save','Delete','List','Export','Validate')) {
            Emit-StoredProc $apiRes $op ($idx++) | Out-Null
            $stats.procs++
        }
    }
}

# shared directives/filters volume
if ($Phase -eq 'all' -or $Phase -eq 'phase6' -or $Phase -eq 'fill') {
    $dirNames = @(
        'acipGrid','acipPager','acipSort','acipExport','acipFileDrop','acipChart','acipBadge',
        'acipMoney','acipPercent','acipTagList','acipUserChip','acipStatus','acipSlaTimer',
        'acipNotes','acipAuditTrail','acipAddress','acipPhone','acipTaxId','acipNaics',
        'acipPolicyNumber','acipClaimNumber','acipBrokerCode','acipRiskScore','acipWizard',
        'acipStep','acipTabset','acipModal','acipTooltip','acipClipboard','acipPrint',
        'acipDirtyCheck','acipDisable','acipRoleIf','acipFeatureIf','acipLegacyDate',
        'acipTypeahead','acipMultiSelect','acipCheckboxList','acipRadioList','acipToggle',
        'acipProgress','acipSparkline','acipMap','acipDocIcon','acipThumbnail','acipUpload',
        'acipDownload','acipVersion','acipDiff','acipComment','acipAssign','acipEscalate',
        'acipPriority','acipQueue','acipFilterBar','acipColumnPicker','acipSavedView',
        'acipBreadcrumb','acipPageHeader','acipEmptyState','acipErrorPanel','acipInfoCallout',
        'acipHelp','acipKeyboard','acipFocusTrap','acipInfiniteScroll','acipStickyHeader',
        'acipResizable','acipDraggable','acipDropZone','acipBarcode','acipQr','acipSignature',
        'acipMask','acipUpper','acipTrim','acipDebounce'
    )
    $i = 0
    foreach ($d in $dirNames) {
        Emit-Directive $d ($i++) | Out-Null
        $stats.directives++
    }
    $filterNames = @(
        'policyNumber','claimNumber','brokerCode','phoneFormat','taxIdFormat','naicsLabel',
        'riskBand','slaBreach','daysAgo','bytes','fileType','auditAction','roleLabel',
        'permissionLabel','featureLabel','invoiceStatus','paymentMethod','reserveType',
        'recoveryType','litigationStage','fraudScore','ocrStatus','workflowState',
        'priorityLabel','assignmentLabel','productLine','coverageCode','deductible',
        'limitFormat','rateFormat','commissionRate','percent','abs','defaultIfEmpty',
        'joinBy','unique','orderByLegacy','searchHighlight','initials','fullName',
        'addressLine','stateName','countryName','currencyCode','yesNoStrict','activeInactive',
        'boolIcon','truncateMiddle','padLeft','titleCase'
    )
    foreach ($f in $filterNames) {
        Emit-Filter $f ($i++) | Out-Null
        $stats.filters++
    }
}

if ($Phase -eq 'all' -or $Phase -eq 'fill') {
    $fi = 0
    foreach ($area in $fillerAreas) {
        Emit-FillerController $area ($fi++) | Out-Null
        $stats.controllers++
        # unused / dead service clones for debt
        $dead = Join-Path $web "modules\legacy\services\$($area)Legacy.service.js"
        Write-Utf8 $dead @"
(function () {
    'use strict';
    // UNUSED since 2018 migration - kept for rollback
    angular.module('apexApp').factory('$($area)LegacyService', function () {
        return { noop: function () { return null; } };
    });
})();
"@
        $stats.services++
    }
}

# unused duplicate services (debt)
if ($Phase -eq 'all' -or $Phase -eq 'phase2') {
    Write-Utf8 (Join-Path $web 'services\customerSvc_get.js') @"
(function () {
    'use strict';
    // DUPLICATE of customers service - older naming from vendor 2017
    angular.module('apexApp').factory('customerSvc_get', ['`$http', function (`$http) {
        return { get: function (id) { return `$http.get('/api/customers/' + id); } };
    }]);
})();
"@
    Write-Utf8 (Join-Path $web 'services\FetchCust.js') @"
(function () {
    'use strict';
    angular.module('apexApp').factory('FetchCust', ['`$http', function (`$http) {
        return { run: function (id) { return `$http.get('/api/customers/' + id).then(function (r) { return r.data; }); } };
    }]);
})();
"@
}

$stats.generatedAt = (Get-Date).ToString('o')
$stats.phase = $Phase
$json = $stats | ConvertTo-Json -Depth 5
Write-Utf8 $inventoryPath $json
Write-Host "Generation complete for phase=$Phase"
Write-Host ($stats | Out-String)
