import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AdminUsersComponent } from './components/admin-users.component';
import { AdminUserDetailComponent } from './components/admin-user-detail.component';
import { AdminPermissionsComponent } from './components/admin-permissions.component';
import { AdminSystemComponent } from './components/admin-system.component';
import { AdminNgService } from './services/admin.service';

@NgModule({
  imports: [CommonModule, FormsModule],
  declarations: [AdminUsersComponent, AdminUserDetailComponent, AdminPermissionsComponent, AdminSystemComponent],
  entryComponents: [AdminUsersComponent, AdminUserDetailComponent, AdminPermissionsComponent, AdminSystemComponent],
  providers: [AdminNgService],
  exports: [AdminUsersComponent, AdminUserDetailComponent, AdminPermissionsComponent, AdminSystemComponent]
})
export class AdminFeatureModule {}
