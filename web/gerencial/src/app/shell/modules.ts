import { Injectable, computed, inject } from '@angular/core';
import { Access } from '@erp/comum/core/access';
import type { AppModule } from '@erp/comum/core/modules';
import { catalogModule } from '../modules/catalog/module';
import { integrationsModule } from '../modules/integrations/module';
import { managementModule } from '../modules/management/module';
import { settingsModule } from '../modules/settings/module';
import { salesModule } from '../modules/sales/module';
import { stockModule } from '../modules/stock/module';

/** Módulos instalados, na ordem em que aparecem. Para tirar um do sistema, basta removê-lo daqui. */
export const MODULES: AppModule[] = [
  salesModule,
  catalogModule,
  stockModule,
  managementModule,
  settingsModule,
  integrationsModule,
];

/** Os módulos que a pessoa pode abrir. */
@Injectable({ providedIn: 'root' })
export class AvailableModules {
  private readonly access = inject(Access);
  readonly list = computed(() => MODULES.filter((m) => this.access.can(m.id)));
}
