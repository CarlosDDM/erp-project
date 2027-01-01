import { Injectable, computed, inject } from '@angular/core';
import type { ModuleId } from './modules';
import { Session } from './session';

const ALL: ModuleId[] = [
  'pdv',
  'sales',
  'catalog',
  'stock',
  'management',
  'settings',
  'integrations',
];

/**
 * Único ponto que decide quais módulos a pessoa pode abrir.
 *
 * PROVISÓRIO: a API ainda não tem login nem permissões, então todo operador vê tudo. Quando tiver, só
 * esta classe muda: a lista passa a vir do login. Esconder a tela é conforto; quem protege os dados é
 * a API, que precisa recusar a chamada de quem não tem permissão. Veja docs/permissoes.md.
 */
@Injectable({ providedIn: 'root' })
export class Access {
  private readonly session = inject(Session);
  private readonly allowed = computed<ReadonlySet<ModuleId>>(
    () => new Set(this.session.operator() ? ALL : []),
  );

  can(module: ModuleId): boolean {
    return this.allowed().has(module);
  }
}
