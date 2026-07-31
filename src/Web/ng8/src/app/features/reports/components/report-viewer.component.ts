import {Inject, Component, OnInit} from '@angular/core';
import { ReportsNgService } from '../services/reports.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-report-viewer',
  template: `
    <div>
      <div class="page-header"><h1>Report Viewer <span class="label label-info">Angular 8</span></h1>
        <button class="btn btn-default" (click)="back()">Back to catalog</button></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <div class="panel panel-default" *ngIf="report && !isLoading">
        <div class="panel-heading"><strong>{{ report.name || report.title }}</strong></div>
        <div class="panel-body">
          <pre style="background:#f5f5f5;padding:12px;">{{ report | json }}</pre>
        </div>
      </div>
    </div>`
})
export class ReportViewerComponent implements OnInit {
  report: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(ReportsNgService) private svc: ReportsNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    const id = this.router.params().reportId;
    this.svc.viewer(id).subscribe(
      data => { this.report = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load report.'; this.isLoading = false; }
    );
  }
  back(): void { this.router.go('app.reports.catalog'); }
}
