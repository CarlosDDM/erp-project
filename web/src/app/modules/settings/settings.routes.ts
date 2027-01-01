import type { Routes } from '@angular/router';
import { CompaniesService } from './companies.service';
import { OptionsService } from './options.service';
import { RolesService } from './roles.service';
import { UsersService } from './users.service';

export default [
  {
    path: '',
    providers: [CompaniesService, UsersService, RolesService, OptionsService],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'lojas' },
      {
        path: 'lojas',
        title: 'Lojas',
        loadComponent: () => import('./companies').then((m) => m.Companies),
      },
      {
        path: 'usuarios',
        title: 'Logins',
        loadComponent: () => import('./users').then((m) => m.Users),
      },
      {
        path: 'perfis',
        title: 'Perfis',
        loadComponent: () => import('./roles').then((m) => m.Roles),
      },
      {
        path: 'opcoes',
        title: 'Opções',
        loadComponent: () => import('./options').then((m) => m.Options),
      },
    ],
  },
] satisfies Routes;
