import type { AppModule } from '../../core/modules';

export const managementModule: AppModule = {
  id: 'management',
  path: 'gestao',
  name: 'Gestão',
  description: 'Resumo, lucro, curva ABC e custos',
  icon: 'report',
  color: '#dcd3f5',
  links: [
    { path: '', label: 'Resumo', icon: 'home' },
    { path: 'relatorios', label: 'Relatórios', icon: 'report' },
  ],
  load: () => import('./management.routes'),
};
