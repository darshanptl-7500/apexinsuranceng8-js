import {Inject, Component, OnInit} from '@angular/core';
import { CustomersService } from '../services/customers.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-customers-list',
  templateUrl: './customers-list.component.html'
})
export class CustomersListComponent implements OnInit {
  items: any[] = [];
  stats: any = {};
  isLoading = true;
  error: string = null;
  searchText = '';
  statusFilter = 'ALL';
  page = 1;
  pageSize = 50;
  total = 0;
  dataSource = 'unknown';
  private searchTimer: any;

  constructor(
    @Inject(CustomersService) private customers: CustomersService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void { this.refresh(); }

  refresh(): void {
    this.isLoading = true;
    this.error = null;
    const params: any = { page: this.page, pageSize: this.pageSize };
    if (this.searchText) { params.q = this.searchText; }
    if (this.statusFilter && this.statusFilter !== 'ALL') { params.status = this.statusFilter; }

    this.customers.list(params).subscribe(
      data => {
        this.items = (data && data.items) || [];
        this.total = (data && data.total) || this.items.length;
        this.stats = (data && data.stats) || {};
        this.dataSource = this.items.length ? 'database' : 'empty';
        this.isLoading = false;
      },
      err => {
        this.items = [];
        this.total = 0;
        this.dataSource = 'demo';
        this.error = (err && err.message)
          ? ('API unavailable — ' + err.message)
          : 'Unable to load customers.';
        this.isLoading = false;
      }
    );
  }

  applyFilters(): void {
    this.page = 1;
    this.refresh();
  }

  onSearchChange(): void {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), 400);
  }

  setPageSize(size: number): void {
    size = parseInt(String(size), 10);
    if ([50, 100, 200].indexOf(size) < 0) { size = 50; }
    this.pageSize = size;
    this.page = 1;
    this.refresh();
  }

  open(row: any): void {
    const id = row && (row.id || row.Id);
    if (!id) { return; }
    this.router.go('app.workbench.record', { type: 'customer', id, tab: 'overview' });
  }

  create(): void { this.router.go('app.customers.create'); }

  nextPage(): void {
    if (this.page * this.pageSize >= this.total) { return; }
    this.page += 1;
    this.refresh();
  }

  prevPage(): void {
    if (this.page <= 1) { return; }
    this.page -= 1;
    this.refresh();
  }
}
