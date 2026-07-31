import {Inject, Component, OnInit} from '@angular/core';
import { BillingService } from '../services/billing.service';

@Component({
  selector: 'acip-payments-list',
  templateUrl: './payments-list.component.html'
})
export class PaymentsListComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(BillingService) private billing: BillingService
  ) {}
  ngOnInit(): void {
    this.billing.payments({ page: 1, pageSize: 50 }).subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load payments.'; this.isLoading = false; }
    );
  }
}
