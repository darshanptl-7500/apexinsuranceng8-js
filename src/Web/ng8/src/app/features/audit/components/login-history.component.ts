import {Inject, Component, OnInit} from '@angular/core';
import { ApiClientService } from '../../../core/services/api-client.service';

@Component({
  selector: 'acip-login-history',
  template: `
    <div>
      <div class="page-header"><h1>Login History <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <table class="table table-striped" *ngIf="!isLoading && items.length">
        <thead><tr><th>When</th><th>User</th><th>IP</th><th>Result</th></tr></thead>
        <tbody>
          <tr *ngFor="let r of items">
            <td>{{ r.timestamp || r.when }}</td>
            <td>{{ r.userName }}</td>
            <td>{{ r.ipAddress || r.ip }}</td>
            <td>{{ r.result || r.status }}</td>
          </tr>
        </tbody>
      </table>
    </div>`
})
export class LoginHistoryComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  ngOnInit(): void {
    this.api.get<any>('/browse/audit/login-history', { page: 1, pageSize: 50 }).subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load login history.'; this.isLoading = false; }
    );
  }
}
