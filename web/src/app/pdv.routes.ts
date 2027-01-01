// As rotas da aplicação do PDV, que tem site próprio. A do Gerencial está em app.routes.ts.
import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { Access } from './core/access';
import { entered } from './core/entered';
import { PdvEnter } from './modules/pdv/pages/enter';

export const routes: Routes = [
  { path: 'entrar', component: PdvEnter, title: 'Entrar' },
  {
    path: '',
    canMatch: [entered, () => inject(Access).can('pdv')],
    loadChildren: () => import('./modules/pdv/pdv.routes'),
  },
  { path: '**', redirectTo: 'entrar' },
];
