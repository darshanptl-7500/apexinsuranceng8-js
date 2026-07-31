import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InvoicesListComponent } from './components/invoices-list.component';
import { InvoiceDetailComponent } from './components/invoice-detail.component';
import { PaymentsListComponent } from './components/payments-list.component';
import { ArAgingComponent } from './components/ar-aging.component';
import { BillingService } from './services/billing.service';

@NgModule({
  imports: [CommonModule, FormsModule],
  declarations: [InvoicesListComponent, InvoiceDetailComponent, PaymentsListComponent, ArAgingComponent],
  entryComponents: [InvoicesListComponent, InvoiceDetailComponent, PaymentsListComponent, ArAgingComponent],
  providers: [BillingService],
  exports: [InvoicesListComponent, InvoiceDetailComponent, PaymentsListComponent, ArAgingComponent]
})
export class BillingFeatureModule {}
