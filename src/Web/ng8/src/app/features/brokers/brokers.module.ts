import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BrokersListComponent } from './components/brokers-list.component';
import { BrokerDetailComponent } from './components/broker-detail.component';
import { BrokersService } from './services/brokers.service';

@NgModule({
  imports: [CommonModule, FormsModule],
  declarations: [BrokersListComponent, BrokerDetailComponent],
  entryComponents: [BrokersListComponent, BrokerDetailComponent],
  providers: [BrokersService],
  exports: [BrokersListComponent, BrokerDetailComponent]
})
export class BrokersFeatureModule {}
