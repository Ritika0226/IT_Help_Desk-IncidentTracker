import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/services/auth.service';
import { LookupApiService } from '../../core/services/api.services';
import { Department } from '../../core/models/models';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule, RouterLink,
    MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule
  ],
  template: `
    <main class="auth-page">
      <section class="showcase-panel" aria-label="Employee account benefits">
        <div class="showcase-content">
          <h1>Get your IT issues in front<br>of the right person.</h1>

          <ol class="steps">
            <li class="active">
              <span class="step-number">1</span>
              <span><strong>Create your account</strong><small>Company email only</small></span>
            </li>
            <li>
              <span class="step-number">2</span>
              <span><strong>Confirm your email</strong><small>Use the link we send</small></span>
            </li>
            <li>
              <span class="step-number">3</span>
              <span><strong>Sign in and raise a ticket</strong><small>It's assigned automatically</small></span>
            </li>
          </ol>
        </div>
      </section>

      <section class="register-panel">
        <div class="register-card">
          <h2>Create your account</h2>
          <p class="subtitle">Use your &#64;company.com email address.</p>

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
              <mat-label>Full name</mat-label>
              <input matInput formControlName="fullName" autocomplete="name">
            </mat-form-field>

            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Company email</mat-label>
              <input matInput type="email" formControlName="email" placeholder="name@company.com" autocomplete="email">
            </mat-form-field>

            <div class="field-row">
              <mat-form-field appearance="outline">
                <mat-label>Employee ID</mat-label>
                <input matInput formControlName="employeeId" placeholder="EMP-1042" autocomplete="off">
              </mat-form-field>

              <mat-form-field appearance="outline">
                <mat-label>Department</mat-label>
                <mat-select formControlName="departmentId">
                  @for (d of departments(); track d.id) {
                    <mat-option [value]="d.id">{{ d.name }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>
            </div>

            <mat-form-field appearance="outline" class="full-width password-field">
              <mat-label>Password</mat-label>
              <input matInput [type]="showPassword() ? 'text' : 'password'" formControlName="password"
                     autocomplete="new-password">
              <button mat-icon-button matSuffix type="button" (click)="showPassword.set(!showPassword())"
                      [attr.aria-label]="showPassword() ? 'Hide password' : 'Show password'"
                      [attr.aria-pressed]="showPassword()">
                <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
              </button>
            </mat-form-field>

            <div class="password-rules" aria-label="Password requirements">
              <span [class.met]="passwordHas('length')">
                <mat-icon>{{ passwordHas('length') ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>
                At least 10 characters
              </span>
              <span [class.met]="passwordHas('uppercase')">
                <mat-icon>{{ passwordHas('uppercase') ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>
                One uppercase letter
              </span>
              <span [class.met]="passwordHas('lowercase')">
                <mat-icon>{{ passwordHas('lowercase') ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>
                One lowercase letter
              </span>
              <span [class.met]="passwordHas('number')">
                <mat-icon>{{ passwordHas('number') ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>
                One number
              </span>
              <span [class.met]="passwordHas('symbol')">
                <mat-icon>{{ passwordHas('symbol') ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>
                One symbol
              </span>
            </div>

            <mat-form-field appearance="outline" class="full-width confirm-field">
              <mat-label>Confirm password</mat-label>
              <input matInput [type]="showPassword() ? 'text' : 'password'" formControlName="confirmPassword"
                     autocomplete="new-password">
            </mat-form-field>

            <button mat-flat-button color="primary" class="create-button" type="submit"
                    [disabled]="form.invalid || loading()">
              {{ loading() ? 'Creating account...' : 'Create account' }}
            </button>
          </form>

          <div class="auth-links">
            <a routerLink="/auth/login">Back to sign in</a>
            <a routerLink="/auth/verify-email">I have a verification token</a>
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
      background: #f5f7fb;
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
      margin: 0 0 76px;
      font-size: clamp(38px, 3.5vw, 56px);
      line-height: 1.12;
      letter-spacing: -0.04em;
      font-weight: 650;
    }

    .steps {
      display: grid;
      gap: 30px;
      margin: 0;
      padding: 0;
      list-style: none;
    }

    .steps li {
      display: flex;
      align-items: center;
      gap: 18px;
      color: #71859b;
    }

    .step-number {
      display: grid;
      place-items: center;
      flex: 0 0 42px;
      width: 42px;
      height: 42px;
      border: 1px solid #2d4054;
      border-radius: 50%;
      color: #71859b;
      font-size: 16px;
    }

    .steps li.active {
      color: #fff;
    }

    .steps li.active .step-number {
      border-color: #0b73ff;
      background: #0b73ff;
      color: #fff;
      box-shadow: 0 0 0 5px rgba(11, 115, 255, 0.12);
    }

    .steps strong,
    .steps small {
      display: block;
    }

    .steps strong {
      margin-bottom: 4px;
      font-size: 17px;
      font-weight: 600;
    }

    .steps small {
      color: #71859b;
      font-size: 14px;
    }

    .steps li.active small {
      color: #91a2b5;
    }

    .register-panel {
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 48px clamp(32px, 7vw, 110px);
      background: #f5f7fb;
    }

    .register-card {
      width: min(100%, 520px);
    }

    h2 {
      margin: 0 0 8px;
      color: #0a1c2d;
      font-size: clamp(38px, 3vw, 48px);
      line-height: 1.05;
      letter-spacing: -0.04em;
      font-weight: 650;
    }

    .subtitle {
      margin: 0 0 28px;
      color: #617184;
      font-size: 17px;
    }

    .alert-error,
    .alert-success {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-bottom: 18px;
      padding: 12px 14px;
      border-radius: 10px;
      font-size: 14px;
    }

    .alert-error {
      background: #feeceb;
      color: #c3312d;
    }

    .alert-success {
      background: #e7f8ef;
      color: #147948;
    }

    .alert-error mat-icon,
    .alert-success mat-icon {
      width: 20px;
      height: 20px;
      font-size: 20px;
    }

    mat-form-field {
      display: block;
      margin-bottom: 10px;
    }

    .field-row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 14px;
    }

    :host ::ng-deep .mat-mdc-text-field-wrapper {
      background: #fff;
      border-radius: 10px;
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
      min-height: 54px;
      padding-top: 14px;
      padding-bottom: 12px;
    }

    :host ::ng-deep .mat-mdc-input-element {
      color: #0a1c2d;
      font-size: 15px;
    }

    .password-field {
      margin-bottom: 2px;
    }

    .password-rules {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 7px 18px;
      margin: 0 0 14px;
      color: #718294;
      font-size: 13px;
    }

    .password-rules span {
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .password-rules mat-icon {
      width: 17px;
      height: 17px;
      font-size: 17px;
    }

    .password-rules .met {
      color: #0da66d;
    }

    .confirm-field {
      margin-bottom: 18px;
    }

    .create-button {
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

    .create-button:disabled {
      background: #80b3f7 !important;
      color: rgba(255, 255, 255, 0.85) !important;
    }

    .auth-links {
      display: flex;
      justify-content: space-between;
      gap: 20px;
      margin-top: 24px;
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
        min-height: 370px;
        padding: 48px 28px;
      }

      .showcase-content {
        max-width: 620px;
      }

      h1 {
        margin-bottom: 44px;
        font-size: clamp(38px, 8vw, 52px);
      }

      .register-panel {
        min-height: 700px;
        padding: 64px 28px;
      }
    }

    @media (max-width: 540px) {
      .showcase-panel {
        min-height: 0;
        padding: 42px 22px;
      }

      h1 {
        margin-bottom: 34px;
        font-size: 38px;
      }

      .steps {
        gap: 24px;
      }

      .register-panel {
        min-height: 0;
        padding: 54px 22px 72px;
      }

      h2 {
        font-size: 37px;
      }

      .subtitle {
        margin-bottom: 24px;
        font-size: 16px;
      }

      .field-row,
      .password-rules {
        grid-template-columns: 1fr;
      }

      .auth-links {
        flex-direction: column;
        align-items: flex-start;
        gap: 14px;
      }
    }
  `]
})
export class RegisterComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly lookups = inject(LookupApiService);

  readonly departments = signal<Department[]>([]);
  readonly loading = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly showPassword = signal(false);

  readonly form = this.fb.group({
    fullName: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    employeeId: ['', [Validators.required]],
    departmentId: [null as number | null],
    password: ['', [
      Validators.required,
      Validators.minLength(10),
      Validators.pattern(/[A-Z]/),
      Validators.pattern(/[a-z]/),
      Validators.pattern(/\d/),
      Validators.pattern(/[^A-Za-z0-9]/)
    ]],
    confirmPassword: ['', [Validators.required]]
  }, { validators: this.passwordsMatch });

  ngOnInit(): void {
    this.lookups.getDepartments().subscribe({ next: (d) => this.departments.set(d) });
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set('');
    this.message.set('');

    const v = this.form.getRawValue();
    this.auth.register({
      fullName: v.fullName!,
      email: v.email!,
      password: v.password!,
      employeeId: v.employeeId!,
      departmentId: v.departmentId
    }).subscribe({
      next: (res) => {
        this.loading.set(false);
        this.message.set(res.message);
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err?.error?.detail || 'Registration failed.');
      }
    });
  }

  passwordHas(rule: 'length' | 'uppercase' | 'lowercase' | 'number' | 'symbol'): boolean {
    const password = this.form.controls.password.value ?? '';
    switch (rule) {
      case 'length': return password.length >= 10;
      case 'uppercase': return /[A-Z]/.test(password);
      case 'lowercase': return /[a-z]/.test(password);
      case 'number': return /\d/.test(password);
      case 'symbol': return /[^A-Za-z0-9]/.test(password);
    }
  }

  private passwordsMatch(control: AbstractControl): ValidationErrors | null {
    const password = control.get('password')?.value;
    const confirmPassword = control.get('confirmPassword')?.value;
    return password && confirmPassword && password !== confirmPassword ? { mismatch: true } : null;
  }
}
