import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { AuthResponse, AuthUser, MessageResponse } from '../models/models';

const TOKEN_KEY = 'resolvex_token';
const USER_KEY = 'resolvex_user';
const LEGACY_TOKEN_KEY = 'ithelpdesk_token';
const LEGACY_USER_KEY = 'ithelpdesk_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly user = signal<AuthUser | null>(this.loadStoredUser());
  readonly currentUser = this.user.asReadonly();
  readonly isAuthenticated = computed(() => {
    const user = this.user();
    const token = this.getToken();
    return !!user && !!token && new Date(user.expiresAtUtc).getTime() > Date.now();
  });
  readonly roles = computed(() => this.user()?.roles ?? []);

  register(payload: {
    fullName: string;
    email: string;
    password: string;
    employeeId: string;
    departmentId?: number | null;
  }): Observable<MessageResponse> {
    return this.http.post<MessageResponse>('/api/auth/register', payload);
  }

  confirmEmail(payload: { email: string; token: string }): Observable<MessageResponse> {
    return this.http.post<MessageResponse>('/api/auth/confirm-email', payload);
  }

  login(payload: { email: string; password: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/login', payload).pipe(
      tap((res) => {
        const user: AuthUser = {
          userId: res.userId,
          email: res.email,
          fullName: res.fullName,
          roles: res.roles,
          expiresAtUtc: res.expiresAtUtc
        };
        localStorage.setItem(TOKEN_KEY, res.accessToken);
        localStorage.setItem(USER_KEY, JSON.stringify(user));
        this.user.set(user);
      })
    );
  }

  forgotPassword(email: string): Observable<MessageResponse> {
    return this.http.post<MessageResponse>('/api/auth/forgot-password', { email });
  }

  resetPassword(payload: { email: string; token: string; newPassword: string }): Observable<MessageResponse> {
    return this.http.post<MessageResponse>('/api/auth/reset-password', payload);
  }

  changePassword(payload: { currentPassword: string; newPassword: string }): Observable<MessageResponse> {
    return this.http.post<MessageResponse>('/api/auth/change-password', payload);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this.user.set(null);
    this.router.navigate(['/auth/login']);
  }

  getToken(): string | null {
    const token = localStorage.getItem(TOKEN_KEY);
    if (token) return token;

    const legacyToken = localStorage.getItem(LEGACY_TOKEN_KEY);
    if (legacyToken) {
      localStorage.setItem(TOKEN_KEY, legacyToken);
      localStorage.removeItem(LEGACY_TOKEN_KEY);
    }
    return legacyToken;
  }

  hasAnyRole(requiredRoles: string[]): boolean {
    const userRoles = this.roles();
    return requiredRoles.some((r) => userRoles.includes(r));
  }

  getDefaultRoute(): string {
    const userRoles = this.roles();
    if (userRoles.includes('SuperAdmin') || userRoles.includes('ITAdmin') || userRoles.includes('SupportManager')) {
      return '/admin';
    }
    if (userRoles.includes('SupportAgent')) {
      return '/agent';
    }
    return '/employee';
  }

  private loadStoredUser(): AuthUser | null {
    try {
      let raw = localStorage.getItem(USER_KEY);
      if (!raw) {
        raw = localStorage.getItem(LEGACY_USER_KEY);
        if (raw) {
          localStorage.setItem(USER_KEY, raw);
          localStorage.removeItem(LEGACY_USER_KEY);
        }
      }
      if (!raw) return null;
      const parsed = JSON.parse(raw) as AuthUser;
      if (new Date(parsed.expiresAtUtc).getTime() <= Date.now()) {
        localStorage.removeItem(TOKEN_KEY);
        localStorage.removeItem(USER_KEY);
        return null;
      }
      return parsed;
    } catch {
      return null;
    }
  }
}
