import {Inject, Component, OnInit} from '@angular/core';
import { ReportsNgService } from '../services/reports.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-report-catalog',
  template: `
    <div>
      <div class="page-header"><h1>Report Catalog <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <div class="list-group" *ngIf="!isLoading">
        <a href="javascript:void(0)" class="list-group-item" *ngFor="let r of items" (click)="open(r)">
          <h4 class="list-group-item-heading">{{ r.name || r.title }}</h4>
          <p class="list-group-item-text text-muted">{{ r.description || r.category }}</p>
        </a>
      </div>
      <p class="text-muted" *ngIf="!isLoading && !items.length">No reports in catalog.</p>
    </div>`
})
export class ReportCatalogComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(ReportsNgService) private svc: ReportsNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    this.svc.catalog().subscribe(
      data => { this.items = (data && data.items) || data || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load catalog.'; this.isLoading = false; }
    );
  }
  open(row: any): void {
    const id = row && (row.id || row.Id || row.code);
    if (id) { this.router.go('app.reports.viewer', { reportId: id }); }
  }
}
