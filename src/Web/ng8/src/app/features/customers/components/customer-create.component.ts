import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { CustomersService } from '../services/customers.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-customer-create',
  templateUrl: './customer-create.component.html'
})
export class CustomerCreateComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  error: string = null;

  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(CustomersService) private customers: CustomersService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    this.form = this.fb.group({
      legalName: ['', Validators.required],
      dba: [''],
      naicsCode: [''],
      status: ['Prospect', Validators.required],
      primaryEmail: ['', Validators.email],
      phone: ['']
    });
  }

  submit(): void {
    if (this.form.invalid) { return; }
    this.isSubmitting = true;
    this.error = null;
    this.customers.create(this.form.value).subscribe(
      created => {
        this.isSubmitting = false;
        const id = created && (created.id || created.Id);
        if (id) {
          this.router.go('app.workbench.record', { type: 'customer', id, tab: 'overview' });
        } else {
          this.router.go('app.customers.list');
        }
      },
      err => {
        this.error = (err && err.message) || 'Unable to create customer.';
        this.isSubmitting = false;
      }
    );
  }

  cancel(): void { this.router.go('app.customers.list'); }
}
