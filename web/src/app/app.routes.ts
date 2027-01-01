import { inject } from '@angular/core';
import { CanMatchFn, Route, Router, Routes } from '@angular/router';
import { Access } from './core/access';
import type { AppModule } from './core/modules';
import { Session } from './core/session';
import { Enter } from './shell/entry/enter';
import { Launcher } from './shell/launcher';
import { ModuleFrame } from './shell/module-frame';
import { MODULES } from './shell/modules';

const entered: CanMatchFn = () =>
  inject(Session).operator() !== null || inject(Router).parseUrl('/entrar');

/**
 * Sem permissão a rota não existe: o endereço digitado cai na tela de módulos, igual a um endereço
 * inventado, e o código do módulo nem é baixado.
 */
export const moduleRoute = (module: AppModule): Route => ({
  path: module.path,
  canMatch: [entered, () => inject(Access).can(module.id)],
  ...(module.ownLayout ? {} : { component: ModuleFrame, data: { module } }),
  loadChildren: module.load,
});

export const routes: Routes = [
  { path: 'entrar', component: Enter, title: 'Entrar' },
  { path: 'inicio', canMatch: [entered], component: Launcher, title: 'Módulos' },
  ...MODULES.map(moduleRoute),
  { path: '**', redirectTo: 'inicio' },
];
