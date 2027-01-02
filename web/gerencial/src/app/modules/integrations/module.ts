import type { AppModule } from '@erp/comum/core/modules';

export const integrationsModule: AppModule = {
  id: 'integrations',
  path: 'integracoes',
  name: 'Integrações',
  description: 'Pedidos de lojas virtuais e vendedores',
  icon: 'integrations',
  links: [
    { path: '', label: 'Pedidos recebidos' },
    { path: 'canais', label: 'Canais' },
  ],
  load: () => import('./integrations.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
