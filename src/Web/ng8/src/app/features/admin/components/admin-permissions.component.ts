import {Inject, Component, OnInit} from '@angular/core';
import { AdminNgService } from '../services/admin.service';

@Component({
  selector: 'acip-admin-permissions',
  templateUrl: './admin-permissions.component.html'
})
export class AdminPermissionsComponent implements OnInit {
  matrix: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(AdminNgService) private admin: AdminNgService
  ) {}
  ngOnInit(): void {
    this.admin.permissions().subscribe(
      data => { this.matrix = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load permissions.'; this.isLoading = false; }
    );
  }
}
