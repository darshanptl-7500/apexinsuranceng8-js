import {Inject, Component, OnInit} from '@angular/core';
import { BrokersService } from '../services/brokers.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-broker-detail',
  templateUrl: './broker-detail.component.html'
})
export class BrokerDetailComponent implements OnInit {
  broker: any = null;
  isLoading = true;
  error: string = null;

  constructor(
    @Inject(BrokersService) private brokers: BrokersService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    const id = this.router.params().brokerId;
    this.brokers.get(id).subscribe(
      data => { this.broker = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load broker.'; this.isLoading = false; }
    );
  }

  back(): void { this.router.go('app.brokers.list'); }
}
