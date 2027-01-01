import type { Routes } from '@angular/router';
import { OverviewService } from './overview/overview.service';
import { PricingService } from './pricing/pricing.service';
import { ReportsService } from './reports/reports.service';

export default [
  {
    path: '',
    providers: [PricingService, ReportsService, OverviewService],
    children: [
      {
        path: '',
        title: 'Resumo',
        loadComponent: () => import('./overview/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'precos',
        title: 'Preços',
        loadComponent: () => import('./pricing/pricing').then((m) => m.Pricing),
      },
      {
        path: 'markup',
        title: 'Markup',
        loadComponent: () => import('./pricing/markups').then((m) => m.Markups),
      },
      {
        path: 'relatorios',
        title: 'Relatórios',
        loadComponent: () => import('./reports/reports').then((m) => m.Reports),
      },
    ],
  },
] satisfies Routes;
