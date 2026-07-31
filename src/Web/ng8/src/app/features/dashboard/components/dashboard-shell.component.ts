import {Inject, Component, Input, OnInit} from '@angular/core';
import { NgSessionService } from '../../../core/services/ng-session.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';
import { DashboardService, DashboardPayload } from '../services/dashboard.service';
import { ACIP_FEATURE_FLAGS } from '../../../core/constants';

/**
 * Unified Angular dashboard shell — replaces DashboardController for
 * executive / underwriter / claims / broker / workQueue states.
 */
@Component({
  selector: 'acip-dashboard-shell',
  templateUrl: './dashboard-shell.component.html'
})
export class DashboardShellComponent implements OnInit {
  @Input() dashboardType: string;

  user: any = {};
  stats: any = {};
  queue: any[] = [];
  filteredQueue: any[] = [];
  recentActivity: any[] = [];
  isLoading = true;
  error: string = null;
  searchText = '';
  statusFilter = 'ALL';
  dataSource = 'unknown';
  demoMode = false;

  constructor(
    @Inject(DashboardService) private dashboardService: DashboardService,
    @Inject(NgSessionService) private session: NgSessionService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    this.user = this.session.getUser() || {};
    if (!this.dashboardType) {
      this.dashboardType = this.resolveType();
    }
    this.demoMode = ACIP_FEATURE_FLAGS.ENABLE_DASHBOARD_DEMO_FALLBACK;
    this.refresh();
  }

  refresh(): void {
    this.isLoading = true;
    this.error = null;
    this.dashboardService.load(this.dashboardType).subscribe(
      (data: DashboardPayload) => {
        this.stats = (data && data.stats) || {};
        this.queue = (data && data.queue) || [];
        this.recentActivity = (data && data.recentActivity) || [];
        this.dataSource = this.queue.length ? 'database' : 'empty';
        this.applyFilters();
        this.isLoading = false;
      },
      err => {
        this.queue = [];
        this.dataSource = 'demo';
        this.error = (err && err.message)
          ? ('API unavailable — ' + err.message)
          : 'Unable to load dashboard.';
        this.isLoading = false;
      }
    );
  }

  applyFilters(): void {
    let rows = this.queue || [];
    if (this.statusFilter && this.statusFilter !== 'ALL') {
      rows = rows.filter(r => (r.status || r.Status) === this.statusFilter);
    }
    if (this.searchText) {
      const q = this.searchText.toLowerCase();
      rows = rows.filter(r => JSON.stringify(r).toLowerCase().indexOf(q) > -1);
    }
    this.filteredQueue = rows;
  }

  navigateTo(state: string, params?: any): void {
    this.router.go(state, params);
  }

  openSubmission(row: any): void {
    const id = row && (row.id || row.Id || row.submissionId);
    if (id) {
      this.router.go('app.workbench.record', { type: 'submission', id, tab: 'overview' });
    }
  }

  openClaim(row: any): void {
    const id = row && (row.id || row.Id || row.claimId);
    if (id) {
      this.router.go('app.workbench.record', { type: 'claim', id, tab: 'overview' });
    }
  }

  openTask(row: any): void {
    const id = row && (row.id || row.Id || row.taskId);
    if (id) {
      this.router.go('app.workflow.tasks');
    }
  }

  createSubmission(): void { this.router.go('app.underwriting.create'); }
  createClaim(): void { this.router.go('app.claims.create'); }
  createTask(): void { this.router.go('app.workflow.create'); }
  createQuote(): void { this.router.go('app.dashboard.newQuote'); }

  private resolveType(): string {
    const name = this.router.currentName() || '';
    if (name.indexOf('executive') > -1) { return 'executive'; }
    if (name.indexOf('underwriter') > -1) { return 'underwriter'; }
    if (name.indexOf('claims') > -1) { return 'claims'; }
    if (name.indexOf('broker') > -1) { return 'broker'; }
    if (name.indexOf('workQueue') > -1) { return 'workQueue'; }
    return 'executive';
  }
}
