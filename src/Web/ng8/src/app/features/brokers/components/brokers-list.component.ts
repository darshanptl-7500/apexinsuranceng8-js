import {Inject, Component, OnInit} from '@angular/core';
import { BrokersService } from '../services/brokers.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-brokers-list',
  templateUrl: './brokers-list.component.html'
})
export class BrokersListComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  searchText = '';
  page = 1;
  pageSize = 50;
  total = 0;

  constructor(
    @Inject(BrokersService) private brokers: BrokersService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void { this.refresh(); }

  refresh(): void {
    this.isLoading = true;
    const params: any = { page: this.page, pageSize: this.pageSize };
    if (this.searchText) { params.q = this.searchText; }
    this.brokers.list(params).subscribe(
      data => {
        this.items = (data && data.items) || [];
        this.total = (data && data.total) || this.items.length;
        this.isLoading = false;
      },
      err => {
        this.error = (err && err.message) || 'Unable to load brokers.';
        this.items = [];
        this.isLoading = false;
      }
    );
  }

  applyFilters(): void { this.page = 1; this.refresh(); }
  open(row: any): void {
    const id = row && (row.id || row.Id);
    if (id) { this.router.go('app.brokers.detail', { brokerId: id }); }
  }
}
