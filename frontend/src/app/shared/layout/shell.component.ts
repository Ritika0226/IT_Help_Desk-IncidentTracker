import { Component, DestroyRef, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { BreakpointObserver } from '@angular/cdk/layout';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatBadgeModule } from '@angular/material/badge';
import { MatMenuModule } from '@angular/material/menu';
import { MatDividerModule } from '@angular/material/divider';
import { AuthService } from '../../core/services/auth.service';
import { SignalRService } from '../../core/services/signalr.service';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [
    CommonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatIconModule,
    MatButtonModule,
    MatBadgeModule,
    MatMenuModule,
    MatDividerModule
  ],
  template: `
    <mat-sidenav-container class="shell-container" [class.dark-theme]="isDark()">
      <mat-sidenav
        class="shell-sidenav"
        [mode]="isMobile() ? 'over' : 'side'"
        [opened]="isMobile() ? sidenavOpen() : true"
        (closedStart)="sidenavOpen.set(false)">
        <div class="brand">
          <img src="assets/resolvex-logo.png?v=3" alt="ResolveX">
          @if (isMobile()) {
            <button mat-icon-button class="close-nav" (click)="closeSidenav()" aria-label="Close navigation">
              <mat-icon>close</mat-icon>
            </button>
          }
        </div>

        <div class="sidebar-shortcuts" aria-label="Quick links">
          <button mat-icon-button routerLink="/employee" aria-label="Dashboard">
            <mat-icon>dashboard</mat-icon>
          </button>
          <button mat-icon-button routerLink="/notifications" aria-label="Notifications">
            <mat-icon>notifications</mat-icon>
          </button>
          <button mat-icon-button (click)="toggleTheme()" [attr.aria-label]="isDark() ? 'Light mode' : 'Dark mode'">
            <mat-icon>{{ isDark() ? 'light_mode' : 'dark_mode' }}</mat-icon>
          </button>
        </div>

        <nav class="nav-list" aria-label="Primary navigation">
          <span class="nav-label">Personal</span>
          <a routerLink="/employee" routerLinkActive="active-link"
             [routerLinkActiveOptions]="{ exact: true }" (click)="closeSidenav()">
            <mat-icon>home</mat-icon>
            <span>Employee Portal</span>
          </a>
          <a routerLink="/employee/create" routerLinkActive="active-link" (click)="closeSidenav()">
            <mat-icon>add_circle_outline</mat-icon>
            <span>Create Ticket</span>
          </a>
          <a routerLink="/employee/assistant" routerLinkActive="active-link" (click)="closeSidenav()">
            <mat-icon>auto_awesome</mat-icon>
            <span>AI Troubleshooter</span>
          </a>

          @if (isAgent()) {
            <a routerLink="/agent" routerLinkActive="active-link" (click)="closeSidenav()">
              <mat-icon>assignment_ind</mat-icon>
              <span>Agent Portal</span>
            </a>
          }

          @if (isAdminOrManager()) {
            <div class="nav-group">
              <button class="nav-group-button" [class.expanded]="managementOpen()" (click)="toggleManagement()">
                <mat-icon>admin_panel_settings</mat-icon>
                <span>Management</span>
                <mat-icon class="chevron">expand_more</mat-icon>
              </button>
              @if (managementOpen()) {
                <div class="nav-sublist">
                  <a routerLink="/admin" routerLinkActive="active-link" [routerLinkActiveOptions]="{ exact: true }" (click)="closeSidenav()">
                    <mat-icon>analytics</mat-icon>
                    <span>Analytics & Reports</span>
                  </a>
                  <a routerLink="/admin/users" routerLinkActive="active-link" (click)="closeSidenav()">
                    <mat-icon>group</mat-icon>
                    <span>Users & Skills</span>
                  </a>
                  <a routerLink="/admin/settings" routerLinkActive="active-link" (click)="closeSidenav()">
                    <mat-icon>tune</mat-icon>
                    <span>Departments & SLA</span>
                  </a>
                  <a routerLink="/admin/audit-logs" routerLinkActive="active-link" (click)="closeSidenav()">
                    <mat-icon>history_edu</mat-icon>
                    <span>Audit Logs</span>
                  </a>
                </div>
              }
            </div>
          }

          <span class="nav-label resources-label">Resources</span>
          <a routerLink="/kb" routerLinkActive="active-link" (click)="closeSidenav()">
            <mat-icon>menu_book</mat-icon>
            <span>Knowledge Base</span>
          </a>
          <a routerLink="/notifications" routerLinkActive="active-link" (click)="closeSidenav()">
            <mat-icon>notifications</mat-icon>
            <span>Notifications</span>
          </a>
        </nav>

      </mat-sidenav>

      <mat-sidenav-content>
        <mat-toolbar class="shell-toolbar">
          @if (isMobile()) {
            <button mat-icon-button class="menu-button" (click)="toggleSidenav()" aria-label="Open navigation">
              <mat-icon>menu</mat-icon>
            </button>
          }
          <div class="toolbar-context">
            <span class="eyebrow">ResolveX workspace</span>
            <strong>Service Desk</strong>
          </div>
          <span class="spacer"></span>

          <button mat-icon-button class="theme-toggle" (click)="toggleTheme()"
                  [attr.aria-label]="isDark() ? 'Switch to light mode' : 'Switch to dark mode'">
            <mat-icon>{{ isDark() ? 'light_mode' : 'dark_mode' }}</mat-icon>
          </button>

          <button mat-icon-button [matMenuTriggerFor]="notifMenu" aria-label="Notifications">
            <mat-icon [matBadge]="signalR.unreadCount()" [matBadgeHidden]="signalR.unreadCount() === 0" matBadgeColor="warn">
              notifications
            </mat-icon>
          </button>

          <mat-menu #notifMenu="matMenu" class="notif-menu">
            <div class="notif-header" (click)="$event.stopPropagation()">
              <strong>Notifications</strong>
              <button mat-button color="primary" (click)="signalR.markAllRead()">Mark all read</button>
            </div>
            <mat-divider></mat-divider>
            @for (n of signalR.notifications().slice(0, 6); track n.id) {
              <button mat-menu-item (click)="openNotification(n.id, n.ticketId)">
                <div class="notif-item" [class.unread]="!n.isRead">
                  <div class="notif-title">{{ n.title }}</div>
                  <div class="notif-msg">{{ n.message }}</div>
                </div>
              </button>
            } @empty {
              <div class="notif-empty">No notifications yet.</div>
            }
            <mat-divider></mat-divider>
            <a mat-menu-item routerLink="/notifications">View all notifications</a>
          </mat-menu>

          <button mat-button class="profile-button" [matMenuTriggerFor]="userMenu">
            <img class="avatar" src="assets/resolvex-avatar.png" alt="User profile">
            <span class="profile-copy">
              <strong>{{ auth.currentUser()?.fullName }}</strong>
              <small>{{ primaryRole() }}</small>
            </span>
            <mat-icon>expand_more</mat-icon>
          </button>
          <mat-menu #userMenu="matMenu">
            <div class="user-meta">
              <div class="user-top">
                <img class="avatar avatar-large" src="assets/resolvex-avatar.png" alt="User profile">
                <div>
                  <div class="email">{{ auth.currentUser()?.email }}</div>
                  <div class="roles">{{ roleLabels().join(', ') }}</div>
                </div>
              </div>
            </div>
            <mat-divider></mat-divider>
            <button mat-menu-item (click)="logout()">
              <mat-icon>logout</mat-icon>
              <span>Logout</span>
            </button>
          </mat-menu>
        </mat-toolbar>

        <main class="shell-main">
          <router-outlet></router-outlet>
        </main>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: [`
    .shell-container {
      height: 100vh;
      --shell-bg: #f5f7fb;
      --shell-surface: #ffffff;
      --shell-text: #0f172a;
      --shell-muted: #64748b;
      --shell-border: #e2e8f0;
      --shell-primary: #4f46e5;
      background: var(--shell-bg);
      color: var(--shell-text);
      transition: background .25s ease, color .25s ease;
    }
    .shell-container.dark-theme {
      --shell-bg: #080f1a;
      --shell-surface: #111827;
      --shell-text: #eef4ff;
      --shell-muted: #94a3b8;
      --shell-border: #263449;
    }
    .shell-sidenav {
      width: 272px;
      background:
        radial-gradient(circle at 15% 0%, rgba(29,211,196,.07), transparent 24%),
        linear-gradient(180deg, #07111f 0%, #0a1423 56%, #08111d 100%);
      color: #dce7f4;
      border-right: 1px solid rgba(148,163,184,.10);
      box-shadow: 16px 0 48px rgba(2,6,23,.28);
    }
    .brand {
      display: flex; align-items: center; gap: 10px;
      margin: 16px 14px 8px;
      padding: 10px 12px;
      background: transparent;
    }
    .brand img {
      display: block;
      width: 100%;
      max-width: 220px;
      height: 58px;
      object-fit: contain;
      border-radius: 0;
      filter: brightness(0) invert(1);
      opacity: .96;
    }
    .close-nav {
      flex: 0 0 auto;
      margin-left: auto;
      color: #475569;
      background: #f1f5f9;
    }
    .sidebar-shortcuts {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 8px;
      margin: 0 14px 12px;
    }
    .sidebar-shortcuts button {
      width: 100%;
      height: 38px;
      color: #70869c;
      border: 1px solid rgba(148,163,184,.10);
      border-radius: 10px;
      background: rgba(15,23,42,.56);
      transition: color .18s ease, border-color .18s ease, background .18s ease;
    }
    .sidebar-shortcuts button:hover {
      color: #2dd4bf;
      border-color: rgba(45,212,191,.24);
      background: rgba(45,212,191,.08);
    }
    .sidebar-shortcuts mat-icon { font-size: 19px; }
    .nav-list { display: flex; flex-direction: column; padding: 12px 14px 16px; }
    .nav-label {
      padding: 0 12px; margin: 8px 0 6px;
      color:#546b82; font-size:.63rem; font-weight:700;
      letter-spacing:.16em; text-transform:uppercase;
    }
    .management-label, .resources-label { margin-top:20px; }
    .nav-list a {
      position:relative; display: flex; align-items: center; gap: 14px; min-height: 48px;
      padding: 0 16px; color: #8298ae; margin: 3px 0; border-radius: 10px;
      text-decoration: none; font-size: .9rem; font-weight: 500;
      transition: background .2s ease, color .2s ease, transform .2s ease;
    }
    .nav-list a:hover {
      background: rgba(45,212,191,.055); color: #d7f7f2; transform: translateX(2px);
    }
    .nav-list a.active-link {
      background: linear-gradient(90deg, rgba(45,212,191,.18), rgba(45,212,191,.055));
      color: #ecfeff;
      box-shadow: inset 0 0 0 1px rgba(45,212,191,.10);
    }
    .nav-list a.active-link::before {
      content:''; position:absolute; left:-14px; width:4px; height:28px;
      border-radius:0 5px 5px 0; background:#2dd4bf;
      box-shadow: 0 0 14px rgba(45,212,191,.55);
    }
    .nav-list mat-icon { color: #94a3b8; }
    .nav-list a.active-link mat-icon { color: #5eead4; }
    .nav-group { margin-top: 8px; }
    .nav-group-button {
      width: 100%;
      display: flex;
      align-items: center;
      gap: 14px;
      min-height: 48px;
      padding: 0 16px;
      border: 0;
      border-radius: 10px;
      background: transparent;
      color: #8298ae;
      font: inherit;
      font-size: .9rem;
      font-weight: 500;
      cursor: pointer;
      text-align: left;
      transition: background .18s ease, color .18s ease;
    }
    .nav-group-button:hover,
    .nav-group-button.expanded {
      color: #d7f7f2;
      background: rgba(45,212,191,.07);
    }
    .nav-group-button mat-icon { color: #70869c; }
    .nav-group-button.expanded mat-icon { color: #5eead4; }
    .nav-group-button .chevron {
      margin-left: auto;
      transition: transform .2s ease;
    }
    .nav-group-button.expanded .chevron { transform: rotate(180deg); }
    .nav-sublist {
      position: relative;
      margin: 4px 0 8px 24px;
      padding-left: 13px;
      border-left: 1px solid rgba(45,212,191,.13);
    }
    .nav-sublist a {
      min-height: 42px;
      padding: 0 12px;
      font-size: .82rem;
    }
    .nav-sublist a::before {
      content: '';
      position: absolute;
      left: -14px;
      width: 5px;
      height: 5px;
      border-radius: 50%;
      background: #30465b;
    }
    .nav-sublist a.active-link::before {
      width: 6px;
      height: 6px;
      background: #2dd4bf;
      box-shadow: 0 0 9px rgba(45,212,191,.5);
    }
    .shell-toolbar {
      position: sticky; top: 0; z-index: 10; height: 72px;
      background: var(--shell-surface); color: var(--shell-text);
      border-bottom: 1px solid var(--shell-border);
      box-shadow: 0 4px 20px rgba(15,23,42,.04);
      transition: background .25s ease, border-color .25s ease;
    }
    .menu-button { margin-right:10px; color:var(--shell-muted); }
    .toolbar-context { display: flex; flex-direction: column; line-height: 1.15; }
    .toolbar-context .eyebrow {
      color: var(--shell-muted); font-size: .68rem; letter-spacing: .13em; text-transform: uppercase;
    }
    .toolbar-context strong { font-size: 1rem; }
    .spacer { flex: 1 1 auto; }
    .theme-toggle { margin-right: 8px; color: var(--shell-muted); }
    .profile-button {
      height: 58px; max-width: 245px; overflow: hidden;
      padding: 5px 10px 5px 6px; border-radius: 15px;
      color: var(--shell-text) !important;
    }
    :host ::ng-deep .profile-button .mdc-button__label {
      display: flex; align-items: center; min-width: 0;
    }
    .avatar {
      display: block; width: 46px; height: 46px; object-fit: cover;
      border-radius: 50%; border: 2px solid #0b73ff;
      box-shadow: 0 6px 16px rgba(11,115,255,.24);
    }
    .avatar-large { width: 48px; height: 48px; border-radius: 50%; flex: 0 0 auto; }
    .profile-copy {
      display: flex; flex-direction: column; align-items: flex-start;
      min-width: 0; max-width: 130px;
      margin: 0 8px; line-height: 1.15;
    }
    .profile-copy strong {
      display: block; width: 100%; overflow: hidden;
      text-overflow: ellipsis; white-space: nowrap;
      color: var(--shell-text);
    }
    .profile-copy small {
      display: block; width: 100%; overflow: hidden;
      color: var(--shell-muted) !important; font-size: .7rem;
      margin-top: 3px; text-overflow: ellipsis; white-space: nowrap;
    }
    .shell-main {
      min-height: calc(100vh - 72px);
      background: var(--shell-bg);
      transition: background .25s ease;
    }
    .notif-header { display: flex; justify-content: space-between; align-items: center; padding: 8px 14px; min-width: 300px; }
    .notif-item { white-space: normal; line-height: 1.3; padding: 4px 0; }
    .notif-item.unread .notif-title { font-weight: 700; color: #1d4ed8; }
    .notif-msg { font-size: 0.8rem; color: #475569; }
    .notif-empty { padding: 14px; color: #64748b; text-align: center; }
    .user-meta { padding: 12px 16px; min-width: 260px; }
    .user-top { display: flex; align-items: center; gap: 12px; }
    .user-meta .email { font-weight: 600; font-size: 0.85rem; }
    .user-meta .roles { font-size: 0.75rem; color: #64748b; }
    .shell-container.dark-theme .profile-copy strong {
      color: #eef4ff !important;
    }
    .shell-container.dark-theme .profile-copy small {
      color: #cbd5e1 !important;
    }
    @media (max-width: 760px) {
      .shell-sidenav { width: 280px; }
      .brand { margin: 12px 12px 6px; }
      .brand img { width: calc(100% - 46px); }
      .toolbar-context { display: none; }
      .profile-copy { display: none; }
      .profile-button { padding: 5px; min-width: 50px; }
    }
  `]
})
export class ShellComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  readonly signalR = inject(SignalRService);
  private readonly router = inject(Router);
  private readonly breakpoint = inject(BreakpointObserver);
  private readonly destroyRef = inject(DestroyRef);
  readonly isDark = signal(localStorage.getItem('resolvex_theme') === 'dark');
  readonly isMobile = signal(false);
  readonly sidenavOpen = signal(false);
  readonly managementOpen = signal(true);

  readonly isAgent = computed(() =>
    this.auth.hasAnyRole(['SupportAgent'])
  );
  readonly isAdminOrManager = computed(() =>
    this.auth.hasAnyRole(['SupportManager', 'ITAdmin', 'SuperAdmin'])
  );

  ngOnInit(): void {
    this.applyTheme();
    this.signalR.start();
    this.breakpoint
      .observe('(max-width: 900px)')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        this.isMobile.set(result.matches);
        if (!result.matches) {
          this.sidenavOpen.set(false);
        }
      });
  }

  ngOnDestroy(): void {
    this.signalR.stop();
  }

  openNotification(id: number, ticketId?: number): void {
    this.signalR.markRead(id);
    if (ticketId) {
      this.router.navigate(['/tickets', ticketId]);
    }
  }

  logout(): void {
    this.signalR.stop();
    this.auth.logout();
  }

  toggleTheme(): void {
    this.isDark.update((value) => !value);
    this.applyTheme();
  }

  toggleSidenav(): void {
    this.sidenavOpen.update((value) => !value);
  }

  toggleManagement(): void {
    this.managementOpen.update((value) => !value);
  }

  closeSidenav(): void {
    if (this.isMobile()) {
      this.sidenavOpen.set(false);
    }
  }

  primaryRole(): string {
    const roles = this.auth.roles();
    const role = ['SuperAdmin', 'ITAdmin', 'SupportManager', 'SupportAgent', 'Employee']
      .find((name) => roles.includes(name)) ?? roles[0] ?? 'Employee';
    return this.roleLabel(role);
  }

  roleLabels(): string[] {
    return this.auth.roles().map((role) => this.roleLabel(role));
  }

  private roleLabel(role: string): string {
    const labels: Record<string, string> = {
      Employee: 'Employee',
      SupportAgent: 'Support Agent',
      SupportManager: 'Support Manager',
      ITAdmin: 'IT Admin',
      SuperAdmin: 'Super Admin'
    };
    return labels[role] ?? role;
  }

  private applyTheme(): void {
    const theme = this.isDark() ? 'dark' : 'light';
    document.documentElement.dataset['theme'] = theme;
    localStorage.setItem('resolvex_theme', theme);
  }
}
