import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

// loadComponent = Lazy Loading: כל מסך נטען רק כשנכנסים אליו
export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./pages/login-page').then((m) => m.LoginPage),
  },
  {
    path: '',
    canActivate: [authGuard], // כל מה שבפנים דורש התחברות
    loadComponent: () => import('./layout/app-layout').then((m) => m.AppLayout),
    children: [
      {
        path: 'services',
        loadComponent: () => import('./pages/services-page').then((m) => m.ServicesPage),
      },
      { path: '', pathMatch: 'full', redirectTo: 'services' },
    ],
  },
  { path: '**', redirectTo: '' },
];