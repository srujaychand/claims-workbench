import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

/** Every page is lazy-loaded (CLAUDE.md §9). */
export const routes: Routes = [
  {
    path: 'login',
    canMatch: [guestGuard],
    title: 'Sign in · Claims Workbench',
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: '',
    canMatch: [authGuard],
    loadComponent: () => import('./core/layout/app-shell').then((m) => m.AppShell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'caseload' },
      {
        path: 'caseload',
        title: 'Caseload · Claims Workbench',
        loadComponent: () => import('./features/caseload/caseload-page').then((m) => m.CaseloadPage),
      },
      {
        path: 'claims/:id',
        title: 'Claim · Claims Workbench',
        loadComponent: () => import('./features/claim-detail/claim-detail-page').then((m) => m.ClaimDetailPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
