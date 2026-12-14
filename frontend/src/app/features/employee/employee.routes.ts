import { Routes } from '@angular/router';

export const EMPLOYEE_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./employee-dashboard.component').then((m) => m.EmployeeDashboardComponent) },
  { path: 'assistant', loadComponent: () => import('./ai-assistant.component').then((m) => m.AiAssistantComponent) },
  { path: 'create', loadComponent: () => import('./create-ticket.component').then((m) => m.CreateTicketComponent) }
];
