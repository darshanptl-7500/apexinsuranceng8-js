import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { CustomersListComponent } from './components/customers-list.component';
import { CustomerCreateComponent } from './components/customer-create.component';
import { CustomersService } from './services/customers.service';

@NgModule({
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  declarations: [CustomersListComponent, CustomerCreateComponent],
  entryComponents: [CustomersListComponent, CustomerCreateComponent],
  providers: [CustomersService],
  exports: [CustomersListComponent, CustomerCreateComponent]
})
export class CustomersFeatureModule {}
