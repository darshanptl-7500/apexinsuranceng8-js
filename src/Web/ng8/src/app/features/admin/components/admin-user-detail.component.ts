import {Inject, Component, OnInit} from '@angular/core';
import { AdminNgService } from '../services/admin.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-admin-user-detail',
  templateUrl: './admin-user-detail.component.html'
})
export class AdminUserDetailComponent implements OnInit {
  user: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(AdminNgService) private admin: AdminNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    const id = this.router.params().userId;
    this.admin.user(id).subscribe(
      data => { this.user = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load user.'; this.isLoading = false; }
    );
  }
  back(): void { this.router.go('app.admin.users'); }
}
