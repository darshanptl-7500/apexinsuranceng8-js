import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NotificationCenterComponent } from './components/notification-center.component';
import { EmailTemplatesComponent } from './components/email-templates.component';
import { NotificationsNgService } from './services/notifications.service';

@NgModule({
  imports: [CommonModule],
  declarations: [NotificationCenterComponent, EmailTemplatesComponent],
  entryComponents: [NotificationCenterComponent, EmailTemplatesComponent],
  providers: [NotificationsNgService],
  exports: [NotificationCenterComponent, EmailTemplatesComponent]
})
export class NotificationsFeatureModule {}
