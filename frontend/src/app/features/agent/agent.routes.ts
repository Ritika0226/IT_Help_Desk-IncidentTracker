import { Routes } from '@angular/router';

export const AGENT_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./agent-portal.component').then((m) => m.AgentPortalComponent) }
];
