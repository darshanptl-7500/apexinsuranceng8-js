import {Inject, Component, OnInit} from '@angular/core';
import { ApiClientService } from '../../../core/services/api-client.service';

@Component({
  selector: 'acip-compliance-reports',
  template: `
    <div>
      <div class="page-header"><h1>Compliance Reports <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <ul class="list-group" *ngIf="!isLoading">
        <li class="list-group-item" *ngFor="let r of items">{{ r.name || r.title }} — {{ r.status || 'Available' }}</li>
      </ul>
      <p class="text-muted" *ngIf="!isLoading && !items.length">No compliance reports.</p>
    </div>`
})
export class ComplianceComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  ngOnInit(): void {
    this.api.get<any>('/browse/audit/compliance', { page: 1, pageSize: 50 }).subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load compliance reports.'; this.isLoading = false; }
    );
  }
}
