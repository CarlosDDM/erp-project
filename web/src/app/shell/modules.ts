import { Injectable, computed, inject } from '@angular/core';
import { Access } from '../core/access';
import type { AppModule } from '../core/modules';
import { catalogModule } from '../modules/catalog/module';
import { integrationsModule } from '../modules/integrations/module';
import { managementModule } from '../modules/management/module';
import { registryModule } from '../modules/registry/module';
import { salesModule } from '../modules/sales/module';
import { stockModule } from '../modules/stock/module';
import { pdvModule } from './pdv-module';

/** Módulos instalados, na ordem em que aparecem. Para tirar um do sistema, basta removê-lo daqui. */
export const MODULES: AppModule[] = [
  pdvModule,
  salesModule,
  catalogModule,
  stockModule,
  managementModule,
  registryModule,
  integrationsModule,
];

/** Os módulos que a pessoa pode abrir. */
@Injectable({ providedIn: 'root' })
export class AvailableModules {
  private readonly access = inject(Access);
  readonly list = computed(() => MODULES.filter((m) => this.access.can(m.id)));
}
