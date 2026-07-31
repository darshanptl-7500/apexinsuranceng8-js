import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NgAuthService } from '../../../core/services/ng-auth.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-forgot-password',
  templateUrl: './forgot-password.component.html'
})
export class ForgotPasswordComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  message: string = null;
  errorMessage: string = null;

  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(NgAuthService) private auth: NgAuthService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    const email = (this.router.params() && this.router.params().email) || '';
    this.form = this.fb.group({ email: [email, [Validators.required, Validators.email]] });
  }

  submit(): void {
    if (this.form.invalid) { return; }
    this.isSubmitting = true;
    this.errorMessage = null;
    this.auth.forgotPassword(this.form.value.email).subscribe(
      () => {
        this.message = 'If an account exists for that email, reset instructions were sent.';
        this.isSubmitting = false;
      },
      err => {
        this.errorMessage = (err && err.message) || 'Unable to process request.';
        this.isSubmitting = false;
      }
    );
  }

  backToLogin(): void { this.router.go('auth.login'); }
}
