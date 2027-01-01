import type { Routes } from '@angular/router';
import { CompaniesService } from './companies.service';
import { RolesService } from './roles.service';
import { UsersService } from './users.service';

export default [
  {
    path: '',
    providers: [CompaniesService, UsersService, RolesService],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'lojas' },
      {
        path: 'lojas',
        title: 'Lojas',
        loadComponent: () => import('./companies').then((m) => m.Companies),
      },
      {
        path: 'usuarios',
        title: 'Usuários',
        loadComponent: () => import('./users').then((m) => m.Users),
      },
      {
        path: 'perfis',
        title: 'Perfis',
        loadComponent: () => import('./roles').then((m) => m.Roles),
      },
    ],
  },
] satisfies Routes;
