import {Inject, Component, OnInit} from '@angular/core';
import { NotificationsNgService } from '../services/notifications.service';

@Component({
  selector: 'acip-notification-center',
  template: `
    <div>
      <div class="page-header"><h1>Notification Center <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <ul class="list-group" *ngIf="!isLoading">
        <li class="list-group-item" *ngFor="let n of items">
          <strong>{{ n.subject || n.title }}</strong>
          <span class="text-muted pull-right">{{ n.createdAt || n.when }}</span>
          <div class="text-muted">{{ n.body || n.message }}</div>
        </li>
      </ul>
      <p class="text-muted" *ngIf="!isLoading && !items.length">No notifications.</p>
    </div>`
})
export class NotificationCenterComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(NotificationsNgService) private svc: NotificationsNgService
  ) {}
  ngOnInit(): void {
    this.svc.center().subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load notifications.'; this.isLoading = false; }
    );
  }
}
