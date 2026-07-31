import {Inject, Component, OnInit} from '@angular/core';
import { AdminNgService } from '../services/admin.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-admin-users',
  templateUrl: './admin-users.component.html'
})
export class AdminUsersComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  searchText = '';
  constructor(
    @Inject(AdminNgService) private admin: AdminNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void { this.refresh(); }
  refresh(): void {
    this.isLoading = true;
    const params: any = { page: 1, pageSize: 50 };
    if (this.searchText) { params.q = this.searchText; }
    this.admin.users(params).subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load users.'; this.isLoading = false; }
    );
  }
  open(row: any): void {
    const id = row && (row.id || row.Id || row.userId);
    if (id) { this.router.go('app.admin.userDetail', { userId: id }); }
  }
}
