import type { AppModule } from '../../core/modules';

export const registryModule: AppModule = {
  id: 'registry',
  path: 'cadastros',
  name: 'Cadastros',
  description: 'Lojas, logins e perfis',
  icon: 'registry',
  links: [
    { path: 'lojas', label: 'Lojas' },
    { path: 'usuarios', label: 'Usuários' },
    { path: 'perfis', label: 'Perfis' },
  ],
  load: () => import('./registry.routes'),
};
