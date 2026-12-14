import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/role.guard';
import { ShellComponent } from './shared/layout/shell.component';

export const routes: Routes = [
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES)
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'employee',
        loadChildren: () => import('./features/employee/employee.routes').then((m) => m.EMPLOYEE_ROUTES)
      },
      {
        path: 'agent',
        canActivate: [roleGuard],
        data: { roles: ['SupportAgent'] },
        loadChildren: () => import('./features/agent/agent.routes').then((m) => m.AGENT_ROUTES)
      },
      {
        path: 'admin',
        canActivate: [roleGuard],
        data: { roles: ['SupportManager', 'ITAdmin', 'SuperAdmin'] },
        loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES)
      },
      {
        path: 'tickets/:id',
        loadComponent: () => import('./features/tickets/ticket-detail.component').then((m) => m.TicketDetailComponent)
      },
      {
        path: 'kb',
        loadComponent: () => import('./features/knowledge-base/kb-list.component').then((m) => m.KbListComponent)
      },
      {
        path: 'notifications',
        loadComponent: () => import('./features/notifications/notifications-page.component').then((m) => m.NotificationsPageComponent)
      },
      { path: '', redirectTo: 'employee', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: 'auth/login' }
];
