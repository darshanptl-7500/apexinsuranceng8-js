import {Inject, Component, OnInit} from '@angular/core';
import { ReportsNgService } from '../services/reports.service';

@Component({
  selector: 'acip-scheduled-reports',
  template: `
    <div>
      <div class="page-header"><h1>Scheduled Reports <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <table class="table table-striped" *ngIf="!isLoading && items.length">
        <thead><tr><th>Name</th><th>Schedule</th><th>Next run</th><th>Status</th></tr></thead>
        <tbody>
          <tr *ngFor="let r of items">
            <td>{{ r.name }}</td>
            <td>{{ r.cron || r.schedule }}</td>
            <td>{{ r.nextRun }}</td>
            <td>{{ r.status }}</td>
          </tr>
        </tbody>
      </table>
    </div>`
})
export class ScheduledReportsComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(ReportsNgService) private svc: ReportsNgService
  ) {}
  ngOnInit(): void {
    this.svc.scheduled().subscribe(
      data => { this.items = (data && data.items) || data || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load schedules.'; this.isLoading = false; }
    );
  }
}
