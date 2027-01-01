import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Session } from './core/session';
import { Enter } from './entry/enter';

const entered: CanActivateFn = () =>
  inject(Session).operator() !== null || inject(Router).parseUrl('/entrar');

export const routes: Routes = [
  { path: 'entrar', component: Enter, title: 'Entrar' },
  { path: 'pdv', canActivate: [entered], loadChildren: () => import('./pdv/pdv.routes') },
  {
    path: 'backoffice',
    canActivate: [entered],
    loadChildren: () => import('./backoffice/backoffice.routes'),
  },
  { path: 'admin', redirectTo: 'backoffice' },
  { path: '**', redirectTo: 'pdv' },
];
