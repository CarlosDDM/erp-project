import type { AppModule } from '../../core/modules';

export const managementModule: AppModule = {
  id: 'management',
  path: 'gestao',
  name: 'Gestão',
  description: 'Resumo, preços, markup, lucro e relatórios',
  icon: 'report',
  color: '#dcd3f5',
  links: [
    { path: '', label: 'Resumo', icon: 'home' },
    { path: 'precos', label: 'Preços', icon: 'price' },
    { path: 'markup', label: 'Markup', icon: 'category' },
    { path: 'relatorios', label: 'Relatórios', icon: 'report' },
  ],
  load: () => import('./management.routes'),
  status: () => import('./module-status.service'),
};
