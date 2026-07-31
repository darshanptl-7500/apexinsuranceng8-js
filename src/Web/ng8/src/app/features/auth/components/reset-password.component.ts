import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NgAuthService } from '../../../core/services/ng-auth.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-reset-password',
  templateUrl: './reset-password.component.html'
})
export class ResetPasswordComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  errorMessage: string = null;
  success = false;
  token = '';

  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(NgAuthService) private auth: NgAuthService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    this.token = (this.router.params() && this.router.params().token) || '';
    this.form = this.fb.group({
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirm: ['', Validators.required]
    });
  }

  submit(): void {
    if (this.form.invalid) { return; }
    if (this.form.value.password !== this.form.value.confirm) {
      this.errorMessage = 'Passwords do not match.';
      return;
    }
    this.isSubmitting = true;
    this.auth.resetPassword(this.token, this.form.value.password).subscribe(
      () => { this.success = true; this.isSubmitting = false; },
      err => {
        this.errorMessage = (err && err.message) || 'Unable to reset password.';
        this.isSubmitting = false;
      }
    );
  }

  backToLogin(): void { this.router.go('auth.login'); }
}
