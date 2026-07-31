import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuditListComponent } from './components/audit-list.component';
import { LoginHistoryComponent } from './components/login-history.component';
import { ComplianceComponent } from './components/compliance.component';
import { AuditService } from './services/audit.service';

@NgModule({
  imports: [CommonModule, FormsModule],
  declarations: [AuditListComponent, LoginHistoryComponent, ComplianceComponent],
  entryComponents: [AuditListComponent, LoginHistoryComponent, ComplianceComponent],
  providers: [AuditService],
  exports: [AuditListComponent, LoginHistoryComponent, ComplianceComponent]
})
export class AuditFeatureModule {}
