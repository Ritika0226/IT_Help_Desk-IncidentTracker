import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-verify-email',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule, RouterLink,
    MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule
  ],
  template: `
    <main class="auth-page">
      <section class="showcase-panel" aria-label="Email verification steps">
        <div class="showcase-content">
          <h1>One quick step<br>to get started.</h1>

          <ol class="steps">
            <li class="active">
              <span class="step-number">1</span>
              <span><strong>Enter your email</strong><small>Use the address you registered with</small></span>
            </li>
            <li class="active">
              <span class="step-number">2</span>
              <span><strong>Paste your verification token</strong><small>Use the token from your email</small></span>
            </li>
            <li>
              <span class="step-number">3</span>
              <span><strong>Sign in and raise a ticket</strong><small>Your account will be ready</small></span>
            </li>
          </ol>
        </div>
      </section>

      <section class="form-panel">
        <div class="form-card">
          <h2>Verify your email</h2>
          <p class="subtitle">Enter your company email and verification token.</p>

          @if (message()) {
            <div class="alert-success" role="status">
              <mat-icon aria-hidden="true">check_circle_outline</mat-icon>
              <span>{{ message() }}</span>
            </div>
          }
          @if (error()) {
            <div class="alert-error" role="alert">
              <mat-icon aria-hidden="true">error_outline</mat-icon>
              <span>{{ error() }}</span>
            </div>
          }

          <form [formGroup]="form" (ngSubmit)="submit()">
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Company email</mat-label>
              <input matInput type="email" formControlName="email" placeholder="name@company.com" autocomplete="email">
            </mat-form-field>

            <mat-form-field appearance="outline" class="full-width token-field">
              <mat-label>Verification token</mat-label>
              <textarea matInput rows="4" formControlName="token" autocomplete="off"></textarea>
            </mat-form-field>

            <button mat-flat-button color="primary" class="action-button" type="submit"
                    [disabled]="form.invalid || loading()">
              {{ loading() ? 'Verifying...' : 'Verify email' }}
            </button>
          </form>

          <div class="auth-links">
            <a routerLink="/auth/login">Back to sign in</a>
            <a routerLink="/auth/register">Create employee account</a>
          </div>
        </div>
      </section>
    </main>
  `,
  styles: [`
    :host { display: block; min-height: 100vh; }
    .auth-page { min-height: 100vh; display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); background: #f5f7fb; }
    .showcase-panel {
      display: flex; align-items: center; justify-content: center; padding: 64px clamp(48px, 6vw, 96px);
      background: radial-gradient(circle at 15% 85%, rgba(11, 114, 255, .11), transparent 34%),
                  linear-gradient(145deg, #071a2c 0%, #0b1f33 52%, #091c2d 100%);
      color: #fff;
    }
    .showcase-content { width: min(100%, 530px); }
    h1 { margin: 0 0 76px; font-size: clamp(38px, 3.5vw, 56px); line-height: 1.12; letter-spacing: -.04em; font-weight: 650; }
    .steps { display: grid; gap: 30px; margin: 0; padding: 0; list-style: none; }
    .steps li { display: flex; align-items: center; gap: 18px; color: #71859b; }
    .step-number {
      display: grid; place-items: center; flex: 0 0 42px; width: 42px; height: 42px;
      border: 1px solid #2d4054; border-radius: 50%; color: #71859b; font-size: 16px;
    }
    .steps li.active { color: #fff; }
    .steps li.active .step-number {
      border-color: #0b73ff; background: #0b73ff; color: #fff;
      box-shadow: 0 0 0 5px rgba(11, 115, 255, .12);
    }
    .steps strong, .steps small { display: block; }
    .steps strong { margin-bottom: 4px; font-size: 17px; font-weight: 600; }
    .steps small { color: #71859b; font-size: 14px; }
    .steps li.active small { color: #91a2b5; }
    .form-panel { display: flex; align-items: center; justify-content: center; padding: 48px clamp(32px, 7vw, 110px); }
    .form-card { width: min(100%, 520px); }
    h2 { margin: 0 0 8px; color: #0a1c2d; font-size: clamp(38px, 3vw, 48px); line-height: 1.05; letter-spacing: -.04em; font-weight: 650; }
    .subtitle { margin: 0 0 34px; color: #617184; font-size: 17px; }
    .alert-error, .alert-success {
      display: flex; align-items: center; gap: 10px; margin-bottom: 20px; padding: 12px 14px;
      border-radius: 10px; font-size: 14px;
    }
    .alert-error { background: #feeceb; color: #c3312d; }
    .alert-success { background: #e7f8ef; color: #147948; }
    .alert-error mat-icon, .alert-success mat-icon { width: 20px; height: 20px; font-size: 20px; }
    mat-form-field { display: block; margin-bottom: 12px; }
    .token-field { margin-bottom: 22px; }
    :host ::ng-deep .mat-mdc-text-field-wrapper { background: #fff; border-radius: 10px; }
    :host ::ng-deep .mdc-notched-outline__leading,
    :host ::ng-deep .mdc-notched-outline__notch,
    :host ::ng-deep .mdc-notched-outline__trailing { border-color: #c9d4df !important; }
    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__leading,
    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__notch,
    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__trailing { border-color: #0b73ff !important; }
    :host ::ng-deep .mat-mdc-form-field-infix { min-height: 54px; padding-top: 14px; padding-bottom: 12px; }
    :host ::ng-deep .mat-mdc-input-element { color: #0a1c2d; font-size: 15px; }
    .action-button {
      width: 100%; height: 58px; border-radius: 10px; background: #0b73ff !important;
      color: #fff !important; font-size: 17px; font-weight: 600; letter-spacing: 0; box-shadow: none;
    }
    .action-button:disabled { background: #80b3f7 !important; color: rgba(255,255,255,.85) !important; }
    .auth-links { display: flex; justify-content: space-between; gap: 20px; margin-top: 24px; font-size: 15px; }
    .auth-links a { color: #0868d9; text-decoration: none; font-weight: 500; }
    .auth-links a:hover { text-decoration: underline; }
    @media (max-width: 900px) {
      .auth-page { grid-template-columns: 1fr; }
      .showcase-panel { min-height: 370px; padding: 48px 28px; }
      .showcase-content { max-width: 620px; }
      h1 { margin-bottom: 44px; font-size: clamp(38px, 8vw, 52px); }
      .form-panel { min-height: 620px; padding: 64px 28px; }
    }
    @media (max-width: 540px) {
      .showcase-panel { min-height: 0; padding: 42px 22px; }
      h1 { margin-bottom: 34px; font-size: 38px; }
      .steps { gap: 24px; }
      .form-panel { min-height: 0; padding: 54px 22px 72px; }
      h2 { font-size: 37px; }
      .subtitle { margin-bottom: 28px; font-size: 16px; }
      .auth-links { flex-direction: column; align-items: flex-start; gap: 14px; }
    }
  `]
})
export class VerifyEmailComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);

  readonly loading = signal(false);
  readonly message = signal('');
  readonly error = signal('');

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    token: ['', [Validators.required]]
  });

  ngOnInit(): void {
    const email = this.route.snapshot.queryParamMap.get('email');
    const token = this.route.snapshot.queryParamMap.get('token');
    if (email) this.form.patchValue({ email });
    if (token) this.form.patchValue({ token });
    if (email && token) this.submit();
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set('');
    this.message.set('');
    this.auth.confirmEmail(this.form.getRawValue()).subscribe({
      next: (r) => {
        this.loading.set(false);
        this.message.set(r.message);
      },
      error: (e) => {
        this.loading.set(false);
        this.error.set(e?.error?.detail || 'Verification failed.');
      }
    });
  }
}
