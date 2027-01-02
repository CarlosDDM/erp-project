import { inject } from '@angular/core';
import { Route, Routes } from '@angular/router';
// As rotas do Gerencial. As do PDV, que é outro site, estão em pdv.routes.ts.
import { Access } from '@erp/comum/core/access';
import type { AppModule } from '@erp/comum/core/modules';
import { entered } from '@erp/comum/core/entered';
import { Enter } from './shell/entry/enter';
import { Launcher } from './shell/launcher';
import { ModuleFrame } from './shell/module-frame';
import { MODULES } from './shell/modules';

/**
 * Sem permissão a rota não existe: o endereço digitado cai na tela de módulos, igual a um endereço inventado,
 * e o código do módulo nem é baixado.
 */
export const moduleRoute = (module: AppModule): Route => ({
  path: module.path,
  canMatch: [entered, () => inject(Access).can(module.id)],
  component: ModuleFrame,
  data: { module },
  loadChildren: module.load,
});

export const routes: Routes = [
  { path: 'entrar', component: Enter, title: 'Entrar' },
  { path: 'inicio', canMatch: [entered], component: Launcher, title: 'Início' },
  ...MODULES.map(moduleRoute),
  // O endereço antigo do módulo continua valendo, com o resto do caminho.
  { path: 'cadastros', redirectTo: 'configuracoes' },
  { path: '**', redirectTo: 'inicio' },
];
