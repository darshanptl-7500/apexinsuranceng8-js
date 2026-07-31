import {Inject, Component, OnInit} from '@angular/core';
import { BillingService } from '../services/billing.service';

@Component({
  selector: 'acip-ar-aging',
  templateUrl: './ar-aging.component.html'
})
export class ArAgingComponent implements OnInit {
  buckets: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(BillingService) private billing: BillingService
  ) {}
  ngOnInit(): void {
    this.billing.aging().subscribe(
      data => {
        this.buckets = (data && (data.buckets || data.items)) || [];
        this.isLoading = false;
      },
      err => { this.error = (err && err.message) || 'Unable to load aging.'; this.isLoading = false; }
    );
  }
}
