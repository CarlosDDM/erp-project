import type { AppModule } from '@erp/comum/core/modules';

export const stockModule: AppModule = {
  id: 'stock',
  path: 'estoque',
  name: 'Estoque',
  description: 'Saldos, entradas, transferências e fornecedores',
  icon: 'stock',
  links: [
    { path: '', label: 'Saldos' },
    { path: 'entradas', label: 'Entradas' },
    { path: 'transferencias', label: 'Transferências' },
    { path: 'fornecedores', label: 'Fornecedores' },
  ],
  load: () => import('./stock.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
