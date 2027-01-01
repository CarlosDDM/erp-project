import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Session } from './core/session';
import { Enter } from './enter';

const entered: CanActivateFn = () =>
  inject(Session).operator() !== null || inject(Router).parseUrl('/entrar');

export const routes: Routes = [
  { path: 'entrar', component: Enter, title: 'Entrar' },
  { path: 'pdv', canActivate: [entered], loadChildren: () => import('./pdv/pdv.routes') },
  { path: 'admin', canActivate: [entered], loadChildren: () => import('./admin/admin.routes') },
  { path: '**', redirectTo: 'pdv' },
];
