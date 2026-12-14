import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./admin-dashboard.component').then((m) => m.AdminDashboardComponent) },
  { path: 'users', loadComponent: () => import('./user-management.component').then((m) => m.UserManagementComponent) },
  { path: 'settings', loadComponent: () => import('./settings-management.component').then((m) => m.SettingsManagementComponent) },
  { path: 'audit-logs', loadComponent: () => import('./audit-logs.component').then((m) => m.AuditLogsComponent) }
];
