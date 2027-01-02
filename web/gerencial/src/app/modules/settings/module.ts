import type { AppModule } from '@erp/comum/core/modules';

export const settingsModule: AppModule = {
  id: 'settings',
  path: 'configuracoes',
  name: 'Configurações',
  description: 'Lojas, logins, perfis e opções do sistema',
  icon: 'settings',
  links: [
    { path: 'lojas', label: 'Lojas' },
    { path: 'usuarios', label: 'Logins' },
    { path: 'perfis', label: 'Perfis' },
    { path: 'opcoes', label: 'Opções' },
  ],
  load: () => import('./settings.routes'),
  top: true,
};
