// As rotas da aplicação do PDV, que tem site próprio. A do Gerencial está em app.routes.ts.
import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { Access } from '@erp/comum/core/access';
import { entered } from '@erp/comum/core/entered';
import { PdvEnter } from './pages/enter';

export const routes: Routes = [
  { path: 'entrar', component: PdvEnter, title: 'Entrar' },
  {
    path: '',
    canMatch: [entered, () => inject(Access).can('pdv')],
    loadChildren: () => import('./pdv.routes'),
  },
  { path: '**', redirectTo: 'entrar' },
];
