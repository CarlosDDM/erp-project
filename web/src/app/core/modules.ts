import type { Routes } from '@angular/router';
import type { Observable } from 'rxjs';
import type { OtherApp } from './apps';
import type { IconName } from './icon-name';

export type ModuleId =
  'pdv' | 'sales' | 'catalog' | 'stock' | 'management' | 'registry' | 'integrations';

/**
 * O que um módulo declara para a casca, e a única coisa que ela conhece dele.
 * O código das telas só é baixado quando o módulo é aberto.
 */
export interface AppModule {
  id: ModuleId;
  /** Primeiro trecho do endereço. */
  path: string;
  name: string;
  description: string;
  icon: IconName;
  links: { path: string; label: string }[];
  /** As telas do módulo; ausente quando ele roda em outro serviço. */
  load?: () => Promise<{ default: Routes }>;
  /** O serviço onde o módulo roda, quando não é este: o bloco leva para lá. */
  app?: OtherApp;
  /**
   * O que a tela de módulos avisa; nulo quando não há o que fazer. Só roda para quem pode abrir o
   * módulo, e pode usar inject().
   */
  status?: () => Promise<{ default: () => Observable<ModuleStatus | null> }>;
}

export interface ModuleStatus {
  /** Quantos itens pedem ação. */
  count?: number;
  label: string;
  tone: 'bad' | 'good' | 'neutral';
}

/** "1 produto sem saldo", ou nada quando não há nenhum. */
export const pending = (
  count: number,
  one: string,
  many: string,
  tone: ModuleStatus['tone'] = 'bad',
): ModuleStatus | null => (count ? { count, label: count === 1 ? one : many, tone } : null);
