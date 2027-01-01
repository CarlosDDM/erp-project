import type { Routes } from '@angular/router';
import type { IconName } from './icon-name';

export type ModuleId = 'pdv' | 'sales' | 'catalog' | 'stock' | 'management' | 'registry';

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
  /** Cor da embalagem na tela de módulos. */
  color: string;
  links: { path: string; label: string; icon: IconName }[];
  /** O módulo desenha o próprio cabeçalho e ocupa a tela toda. */
  ownLayout?: boolean;
  load: () => Promise<{ default: Routes }>;
}
