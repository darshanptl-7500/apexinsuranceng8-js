import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { LoginComponent } from './components/login.component';
import { ForgotPasswordComponent } from './components/forgot-password.component';
import { ResetPasswordComponent } from './components/reset-password.component';
import { MfaComponent } from './components/mfa.component';
import { AuthFeatureService } from './services/auth-feature.service';

@NgModule({
  imports: [CommonModule, ReactiveFormsModule],
  declarations: [
    LoginComponent,
    ForgotPasswordComponent,
    ResetPasswordComponent,
    MfaComponent
  ],
  entryComponents: [
    LoginComponent,
    ForgotPasswordComponent,
    ResetPasswordComponent,
    MfaComponent
  ],
  providers: [AuthFeatureService],
  exports: [
    LoginComponent,
    ForgotPasswordComponent,
    ResetPasswordComponent,
    MfaComponent
  ]
})
export class AuthFeatureModule {}
