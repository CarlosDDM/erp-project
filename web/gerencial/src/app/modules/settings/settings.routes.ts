import type { Routes } from '@angular/router';
import { CompaniesService } from './stores/companies.service';
import { OptionsService } from './options/options.service';
import { RolesService } from './roles/roles.service';
import { UsersService } from './logins/users.service';

export default [
  {
    path: '',
    providers: [CompaniesService, UsersService, RolesService, OptionsService],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'lojas' },
      {
        path: 'lojas',
        title: 'Lojas',
        loadComponent: () => import('./stores/companies').then((m) => m.Companies),
      },
      {
        path: 'usuarios',
        title: 'Logins',
        loadComponent: () => import('./logins/users').then((m) => m.Users),
      },
      {
        path: 'perfis',
        title: 'Perfis',
        loadComponent: () => import('./roles/roles').then((m) => m.Roles),
      },
      {
        path: 'opcoes',
        title: 'Opções',
        loadComponent: () => import('./options/options').then((m) => m.Options),
      },
    ],
  },
] satisfies Routes;
