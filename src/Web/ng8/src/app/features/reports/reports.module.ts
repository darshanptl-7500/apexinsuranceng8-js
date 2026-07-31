import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReportCatalogComponent } from './components/report-catalog.component';
import { ScheduledReportsComponent } from './components/scheduled-reports.component';
import { ReportViewerComponent } from './components/report-viewer.component';
import { ReportsNgService } from './services/reports.service';

@NgModule({
  imports: [CommonModule],
  declarations: [ReportCatalogComponent, ScheduledReportsComponent, ReportViewerComponent],
  entryComponents: [ReportCatalogComponent, ScheduledReportsComponent, ReportViewerComponent],
  providers: [ReportsNgService],
  exports: [ReportCatalogComponent, ScheduledReportsComponent, ReportViewerComponent]
})
export class ReportsFeatureModule {}
