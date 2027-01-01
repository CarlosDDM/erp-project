import type { AppModule } from '../../core/modules';

export const stockModule: AppModule = {
  id: 'stock',
  path: 'estoque',
  name: 'Estoque',
  description: 'Saldos, compras, transferências e fornecedores',
  icon: 'stock',
  links: [
    { path: '', label: 'Saldos' },
    { path: 'compras', label: 'Compras' },
    { path: 'transferencias', label: 'Transferências' },
    { path: 'fornecedores', label: 'Fornecedores' },
  ],
  load: () => import('./stock.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
