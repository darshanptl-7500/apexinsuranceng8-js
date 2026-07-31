import {Inject, Component, OnInit} from '@angular/core';
import { BillingService } from '../services/billing.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-invoice-detail',
  templateUrl: './invoice-detail.component.html'
})
export class InvoiceDetailComponent implements OnInit {
  invoice: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(BillingService) private billing: BillingService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    const id = this.router.params().invoiceId;
    this.billing.invoice(id).subscribe(
      data => { this.invoice = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load invoice.'; this.isLoading = false; }
    );
  }
  back(): void { this.router.go('app.billing.invoices'); }
}
