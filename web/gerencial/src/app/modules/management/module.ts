import type { AppModule } from '@erp/comum/core/modules';

export const managementModule: AppModule = {
  id: 'management',
  path: 'gestao',
  name: 'Gestão',
  description: 'Resumo, preços, markup e relatórios',
  icon: 'management',
  links: [
    { path: '', label: 'Resumo' },
    { path: 'precos', label: 'Preços' },
    { path: 'markup', label: 'Markup' },
    { path: 'relatorios', label: 'Relatórios' },
  ],
  load: () => import('./management.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
