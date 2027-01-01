import type { Routes } from '@angular/router';
import { OverviewService } from './overview/overview.service';
import { ReportsService } from './reports/reports.service';

export default [
  {
    path: '',
    providers: [ReportsService, OverviewService],
    children: [
      {
        path: '',
        title: 'Resumo',
        loadComponent: () => import('./overview/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'relatorios',
        title: 'Relatórios',
        loadComponent: () => import('./reports/reports').then((m) => m.Reports),
      },
    ],
  },
] satisfies Routes;
