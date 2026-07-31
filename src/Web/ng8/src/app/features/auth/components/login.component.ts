import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NgAuthService } from '../../../core/services/ng-auth.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';
import { ACIP_FEATURE_FLAGS } from '../../../core/constants';

@Component({
  selector: 'acip-login',
  templateUrl: './login.component.html'
})
export class LoginComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  errorMessage: string = null;
  sessionExpired = false;
  mfaEnabled = ACIP_FEATURE_FLAGS.ENABLE_MFA;

  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(NgAuthService) private auth: NgAuthService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    const params = this.router.params();
    this.sessionExpired = params.expired === 'true' || params.expired === true;
    if (this.sessionExpired) {
      this.errorMessage = 'Your session has expired. Please sign in again.';
    }
    this.form = this.fb.group({
      username: ['', Validators.required],
      password: ['', Validators.required],
      rememberMe: [false]
    });
  }

  login(): void {
    if (this.form.invalid) { return; }
    this.isSubmitting = true;
    this.errorMessage = null;
    this.auth.login(this.form.value).subscribe(
      response => {
        if (this.mfaEnabled && response.requiresMfa) {
          if (window.sessionStorage && response.challengeId) {
            sessionStorage.setItem('acip_mfa_challenge', response.challengeId);
          }
          this.router.go('auth.mfa', { challengeId: response.challengeId });
        } else {
          this.router.go(this.auth.getHomeState(response));
        }
        this.isSubmitting = false;
      },
      error => {
        this.errorMessage = (error && error.message) || 'Invalid username or password.';
        this.isSubmitting = false;
      }
    );
  }

  goToForgotPassword(): void {
    const email = (this.form.value && this.form.value.username) || '';
    this.router.go('auth.forgotPassword', email ? { email } : {});
  }
}
