import {Inject, Component, OnInit} from '@angular/core';
import { NotificationsNgService } from '../services/notifications.service';

@Component({
  selector: 'acip-email-templates',
  template: `
    <div>
      <div class="page-header"><h1>Email Templates <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <table class="table table-striped" *ngIf="!isLoading && items.length">
        <thead><tr><th>Code</th><th>Name</th><th>Channel</th><th>Status</th></tr></thead>
        <tbody>
          <tr *ngFor="let t of items">
            <td>{{ t.code }}</td>
            <td>{{ t.name }}</td>
            <td>{{ t.channel || 'Email' }}</td>
            <td>{{ t.status || 'Active' }}</td>
          </tr>
        </tbody>
      </table>
    </div>`
})
export class EmailTemplatesComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(NotificationsNgService) private svc: NotificationsNgService
  ) {}
  ngOnInit(): void {
    this.svc.templates().subscribe(
      data => { this.items = (data && data.items) || data || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load templates.'; this.isLoading = false; }
    );
  }
}
