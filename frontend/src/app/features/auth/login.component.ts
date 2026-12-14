import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule, RouterLink,
    MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule
  ],
  template: `
    <main class="auth-page">
      <section class="showcase-panel" aria-label="ResolveX ticket overview">
        <div class="showcase-content">
          <h1>Every ticket,<br>tracked to<br>resolution.</h1>

          <div class="ticket-progress" aria-label="Ticket progress">
            <div class="progress-line">
              <span class="progress-dot complete"></span>
              <span class="progress-segment complete"></span>
              <span class="progress-dot complete"></span>
              <span class="progress-segment complete"></span>
              <span class="progress-dot active"></span>
              <span class="progress-segment"></span>
              <span class="progress-dot"></span>
            </div>
            <div class="progress-labels">
              <span>Open</span>
              <span>Assigned</span>
              <span class="active">In progress</span>
              <span>Resolved</span>
            </div>
          </div>

          <div class="ticket-preview">
            <span class="ticket-id">INC-2026-0042</span>
            <strong>Network outage, Finance floor</strong>
            <div class="ticket-bar"><span></span></div>
            <span class="ticket-sla">SLA: 1h 12m left</span>
          </div>
        </div>
      </section>

      <section class="login-panel">
        <div class="login-card">
          <h2>Sign in</h2>
          <p class="subtitle">Use your company email and password.</p>

          @if (error()) {
            <div class="alert-error" role="alert">
              <mat-icon aria-hidden="true">error_outline</mat-icon>
              <span>{{ error() }}</span>
            </div>
          }

          <form [formGroup]="form" (ngSubmit)="submit()">
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Work email</mat-label>
              <input matInput type="email" formControlName="email" placeholder="name@company.com" autocomplete="email">
            </mat-form-field>

            <mat-form-field appearance="outline" class="full-width password-field">
              <mat-label>Password</mat-label>
              <input matInput [type]="showPassword() ? 'text' : 'password'" formControlName="password"
                     autocomplete="current-password">
              <button mat-icon-button matSuffix type="button" (click)="showPassword.set(!showPassword())"
                      [attr.aria-label]="showPassword() ? 'Hide password' : 'Show password'"
                      [attr.aria-pressed]="showPassword()">
                <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
              </button>
            </mat-form-field>

            <button mat-flat-button color="primary" class="sign-in-button" type="submit"
                    [disabled]="form.invalid || loading()">
              {{ loading() ? 'Signing in...' : 'Sign in' }}
            </button>
          </form>

          <div class="auth-links">
            <a routerLink="/auth/forgot-password">Forgot password?</a>
            <a routerLink="/auth/register">Create employee account</a>
          </div>
        </div>
      </section>
    </main>
  `,
  styles: [`
    :host { display: block; min-height: 100vh; }

    .auth-page {
      min-height: 100vh;
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
      background: #f4f7fb;
    }

    .showcase-panel {
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 64px clamp(48px, 6vw, 96px);
      background:
        radial-gradient(circle at 15% 85%, rgba(11, 114, 255, 0.11), transparent 34%),
        linear-gradient(145deg, #071a2c 0%, #0b1f33 52%, #091c2d 100%);
      color: #fff;
    }

    .showcase-content {
      width: min(100%, 530px);
    }

    h1 {
      margin: 0 0 66px;
      font-size: clamp(48px, 4.4vw, 68px);
      line-height: 1.04;
      letter-spacing: -0.045em;
      font-weight: 650;
    }

    .ticket-progress {
      margin-bottom: 48px;
    }

    .progress-line {
      display: grid;
      grid-template-columns: 18px 1fr 18px 1fr 18px 1fr 18px;
      align-items: center;
      margin: 0 2px 17px;
    }

    .progress-dot {
      width: 18px;
      height: 18px;
      border-radius: 50%;
      background: #26394d;
      border: 2px solid #33485d;
      box-sizing: border-box;
    }

    .progress-dot.complete {
      background: #2ed99b;
      border-color: #2ed99b;
      box-shadow: 0 0 20px rgba(46, 217, 155, 0.2);
    }

    .progress-dot.active {
      background: #0b73ff;
      border-color: #0b73ff;
      box-shadow: 0 0 0 5px rgba(11, 115, 255, 0.15);
    }

    .progress-segment {
      height: 2px;
      background: #26394d;
    }

    .progress-segment.complete {
      background: #2ed99b;
    }

    .progress-labels {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      color: #8595a7;
      font-size: 15px;
    }

    .progress-labels span:nth-child(2),
    .progress-labels span:nth-child(3) {
      text-align: center;
    }

    .progress-labels span:last-child {
      text-align: right;
    }

    .progress-labels .active {
      color: #fff;
      font-weight: 600;
    }

    .ticket-preview {
      display: flex;
      flex-direction: column;
      gap: 13px;
      padding: 30px 34px 28px;
      border: 1px solid rgba(95, 138, 181, 0.22);
      border-radius: 18px;
      background: rgba(20, 42, 62, 0.82);
      box-shadow: 0 24px 60px rgba(0, 0, 0, 0.18);
    }

    .ticket-id {
      color: #8397ad;
      font-size: 13px;
      letter-spacing: 0.04em;
      text-transform: uppercase;
    }

    .ticket-preview strong {
      font-size: 21px;
      line-height: 1.35;
      letter-spacing: -0.01em;
    }

    .ticket-bar {
      height: 8px;
      overflow: hidden;
      border-radius: 99px;
      background: #26394d;
    }

    .ticket-bar span {
      display: block;
      width: 72%;
      height: 100%;
      background: linear-gradient(90deg, #f0aa00, #ffc400);
    }

    .ticket-sla {
      color: #ffbc16;
      font-size: 15px;
    }

    .login-panel {
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 48px clamp(32px, 8vw, 130px);
      background: #f5f7fb;
    }

    .login-card {
      width: min(100%, 475px);
    }

    h2 {
      margin: 0 0 10px;
      color: #0a1c2d;
      font-size: clamp(40px, 3.3vw, 52px);
      line-height: 1;
      letter-spacing: -0.04em;
      font-weight: 650;
    }

    .subtitle {
      margin: 0 0 38px;
      color: #617184;
      font-size: 18px;
    }

    .alert-error {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-bottom: 24px;
      padding: 13px 15px;
      border-radius: 10px;
      background: #feeceb;
      color: #c3312d;
      font-size: 14px;
    }

    .alert-error mat-icon {
      width: 20px;
      height: 20px;
      font-size: 20px;
    }

    mat-form-field {
      display: block;
      margin-bottom: 13px;
    }

    :host ::ng-deep .mat-mdc-text-field-wrapper {
      background: #fff;
      border-radius: 11px;
    }

    :host ::ng-deep .mdc-notched-outline__leading,
    :host ::ng-deep .mdc-notched-outline__notch,
    :host ::ng-deep .mdc-notched-outline__trailing {
      border-color: #c9d4df !important;
    }

    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__leading,
    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__notch,
    :host ::ng-deep .mat-mdc-form-field.mat-focused .mdc-notched-outline__trailing {
      border-color: #0b73ff !important;
    }

    :host ::ng-deep .mat-mdc-form-field-infix {
      min-height: 58px;
      padding-top: 16px;
      padding-bottom: 14px;
    }

    :host ::ng-deep .mat-mdc-form-field-label {
      color: #5f7185;
    }

    :host ::ng-deep .mat-mdc-input-element {
      color: #0a1c2d;
      font-size: 16px;
    }

    .password-field {
      margin-bottom: 24px;
    }

    .sign-in-button {
      width: 100%;
      height: 58px;
      border-radius: 10px;
      background: #0b73ff !important;
      color: #fff !important;
      font-size: 17px;
      font-weight: 600;
      letter-spacing: 0;
      box-shadow: none;
    }

    .sign-in-button:disabled {
      background: #80b3f7 !important;
      color: rgba(255, 255, 255, 0.85) !important;
    }

    .auth-links {
      display: flex;
      justify-content: space-between;
      gap: 20px;
      margin-top: 27px;
      font-size: 15px;
    }

    .auth-links a {
      color: #0868d9;
      text-decoration: none;
      font-weight: 500;
    }

    .auth-links a:hover {
      text-decoration: underline;
    }

    @media (max-width: 900px) {
      .auth-page {
        grid-template-columns: 1fr;
      }

      .showcase-panel {
        min-height: 390px;
        padding: 48px 28px;
      }

      .showcase-content {
        max-width: 620px;
      }

      h1 {
        margin-bottom: 42px;
        font-size: clamp(40px, 9vw, 58px);
      }

      .ticket-progress {
        margin-bottom: 34px;
      }

      .login-panel {
        min-height: 600px;
        padding: 64px 28px;
      }
    }

    @media (max-width: 540px) {
      .showcase-panel {
        min-height: 0;
        padding: 42px 22px;
      }

      h1 {
        margin-bottom: 36px;
        font-size: 40px;
      }

      .progress-labels {
        font-size: 12px;
      }

      .ticket-preview {
        padding: 24px;
      }

      .ticket-preview strong {
        font-size: 18px;
      }

      .login-panel {
        min-height: 0;
        padding: 54px 22px 72px;
      }

      h2 {
        font-size: 38px;
      }

      .subtitle {
        margin-bottom: 30px;
        font-size: 16px;
      }

      .auth-links {
        flex-direction: column;
        align-items: flex-start;
        gap: 14px;
      }
    }
  `]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly error = signal('');
  readonly showPassword = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set('');

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigateByUrl(this.auth.getDefaultRoute());
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err?.error?.detail || 'Invalid login attempt.');
      }
    });
  }
}
