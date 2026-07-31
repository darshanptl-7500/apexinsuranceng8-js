import {Inject, Component, OnInit} from '@angular/core';
import { AuditService } from '../services/audit.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-audit-log',
  templateUrl: './audit-list.component.html'
})
export class AuditListComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  searchText = '';
  total = 0;
  constructor(
    @Inject(AuditService) private svc: AuditService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void { this.refresh(); }
  refresh(): void {
    this.isLoading = true;
    const params: any = { page: 1, pageSize: 50 };
    if (this.searchText) { params.q = this.searchText; }
    this.svc.list(params).subscribe(
      data => {
        this.items = (data && data.items) || [];
        this.total = (data && data.total) || this.items.length;
        this.isLoading = false;
      },
      err => {
        this.error = (err && err.message) || 'Unable to load data.';
        this.items = [];
        this.isLoading = false;
      }
    );
  }
  applyFilters(): void { this.refresh(); }
  open(_row: any): void {}
}
