import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NgAuthService } from '../../../core/services/ng-auth.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-mfa',
  templateUrl: './mfa.component.html'
})
export class MfaComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  errorMessage: string = null;
  challengeId = '';

  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(NgAuthService) private auth: NgAuthService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}

  ngOnInit(): void {
    const params = this.router.params() || {};
    this.challengeId = params.challengeId ||
      (window.sessionStorage && sessionStorage.getItem('acip_mfa_challenge')) || '';
    this.form = this.fb.group({
      code: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]]
    });
  }

  submit(): void {
    if (this.form.invalid) { return; }
    this.isSubmitting = true;
    this.auth.completeMfaLogin(this.challengeId, this.form.value.code).subscribe(
      response => {
        this.isSubmitting = false;
        this.router.go(this.auth.getHomeState(response));
      },
      err => {
        this.errorMessage = (err && err.message) || 'Invalid verification code.';
        this.isSubmitting = false;
      }
    );
  }

  backToLogin(): void { this.router.go('auth.login'); }
}
