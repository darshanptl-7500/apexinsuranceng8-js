import {Inject, Component, OnInit} from '@angular/core';
import { BillingService } from '../services/billing.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-invoices-list',
  templateUrl: './invoices-list.component.html'
})
export class InvoicesListComponent implements OnInit {
  items: any[] = [];
  stats: any = {};
  isLoading = true;
  error: string = null;
  searchText = '';
  statusFilter = 'ALL';
  page = 1;
  pageSize = 50;
  total = 0;

  constructor(
    @Inject(BillingService) private billing: BillingService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void { this.refresh(); }

  refresh(): void {
    this.isLoading = true;
    const params: any = { page: this.page, pageSize: this.pageSize };
    if (this.searchText) { params.q = this.searchText; }
    if (this.statusFilter !== 'ALL') { params.status = this.statusFilter; }
    this.billing.invoices(params).subscribe(
      data => {
        this.items = (data && data.items) || [];
        this.total = (data && data.total) || this.items.length;
        this.stats = (data && data.stats) || {};
        this.isLoading = false;
      },
      err => {
        this.error = (err && err.message) || 'Unable to load invoices.';
        this.items = [];
        this.isLoading = false;
      }
    );
  }

  applyFilters(): void { this.page = 1; this.refresh(); }
  open(row: any): void {
    const id = row && (row.id || row.Id || row.invoiceId);
    if (id) { this.router.go('app.billing.invoiceDetail', { invoiceId: id }); }
  }
}
