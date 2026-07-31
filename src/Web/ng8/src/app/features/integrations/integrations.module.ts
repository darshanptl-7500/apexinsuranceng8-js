import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { IntegrationHealthComponent } from './components/integration-health.component';
import { IntegrationsNgService } from './services/integrations.service';

@NgModule({
  imports: [CommonModule],
  declarations: [IntegrationHealthComponent],
  entryComponents: [IntegrationHealthComponent],
  providers: [IntegrationsNgService],
  exports: [IntegrationHealthComponent]
})
export class IntegrationsFeatureModule {}
