import type { AppModule } from '../../core/modules';

export const registryModule: AppModule = {
  id: 'registry',
  path: 'cadastros',
  name: 'Cadastros',
  description: 'Lojas, usuários e perfis',
  icon: 'store',
  color: '#ffdcb0',
  links: [
    { path: 'lojas', label: 'Lojas', icon: 'store' },
    { path: 'usuarios', label: 'Usuários', icon: 'user' },
    { path: 'perfis', label: 'Perfis', icon: 'role' },
  ],
  load: () => import('./registry.routes'),
  status: () => import('./module-status.service'),
};
