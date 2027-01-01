import type { Routes } from '@angular/router';
import { CashSessionsService } from './cash-sessions.service';

export default [
  {
    path: '',
    providers: [CashSessionsService],
    children: [
      { path: '', title: 'Vendas', loadComponent: () => import('./orders').then((m) => m.Orders) },
      {
        path: 'devolucoes',
        title: 'Devoluções',
        loadComponent: () => import('./returns').then((m) => m.Returns),
      },
      {
        path: 'caixas',
        title: 'Caixas',
        loadComponent: () => import('./registers').then((m) => m.Registers),
      },
    ],
  },
] satisfies Routes;
