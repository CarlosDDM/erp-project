import type { AppModule } from '@erp/comum/core/modules';

export const salesModule: AppModule = {
  id: 'sales',
  path: 'vendas',
  name: 'Vendas',
  description: 'Vendas feitas, devoluções e caixas',
  icon: 'sales',
  links: [
    { path: '', label: 'Vendas' },
    { path: 'devolucoes', label: 'Devoluções' },
    { path: 'caixas', label: 'Caixas' },
  ],
  load: () => import('./sales.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
