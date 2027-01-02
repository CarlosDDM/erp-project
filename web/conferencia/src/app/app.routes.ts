// As rotas da aplicação de Conferência, que tem site próprio. A do Gerencial está em app.routes.ts.
import { Routes } from '@angular/router';
import { entered } from '@erp/comum/core/entered';
import { CountingEnter } from './pages/enter';

export const routes: Routes = [
  { path: 'entrar', component: CountingEnter, title: 'Entrar' },
  {
    path: '',
    canMatch: [entered],
    loadComponent: () => import('./pages/notes').then((m) => m.Notes),
    pathMatch: 'full',
    title: 'Conferência',
  },
  {
    path: 'nota/:id',
    canMatch: [entered],
    loadComponent: () => import('./pages/count').then((m) => m.Count),
    title: 'Contagem',
  },
  { path: '**', redirectTo: 'entrar' },
];
