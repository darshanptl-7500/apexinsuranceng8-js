import {Inject, Component, OnInit} from '@angular/core';
import { AdminNgService } from '../services/admin.service';

@Component({
  selector: 'acip-admin-system',
  templateUrl: './admin-system.component.html'
})
export class AdminSystemComponent implements OnInit {
  config: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(AdminNgService) private admin: AdminNgService
  ) {}
  ngOnInit(): void {
    this.admin.systemConfig().subscribe(
      data => { this.config = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load system config.'; this.isLoading = false; }
    );
  }
}
