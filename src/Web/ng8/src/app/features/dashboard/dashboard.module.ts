import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DashboardShellComponent } from './components/dashboard-shell.component';
import { DashboardService } from './services/dashboard.service';

@NgModule({
  imports: [CommonModule, FormsModule],
  declarations: [DashboardShellComponent],
  entryComponents: [DashboardShellComponent],
  providers: [DashboardService],
  exports: [DashboardShellComponent]
})
export class DashboardFeatureModule {}
