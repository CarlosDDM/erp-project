import type { AppModule } from '../../core/modules';

export const stockModule: AppModule = {
  id: 'stock',
  path: 'estoque',
  name: 'Estoque',
  description: 'Saldos, compras, transferências e fornecedores',
  icon: 'stock',
  color: '#c5e8cf',
  links: [
    { path: '', label: 'Estoque', icon: 'stock' },
    { path: 'compras', label: 'Compras', icon: 'purchase' },
    { path: 'transferencias', label: 'Transferências', icon: 'transfer' },
    { path: 'fornecedores', label: 'Fornecedores', icon: 'supplier' },
  ],
  load: () => import('./stock.routes'),
  status: () => import('./module-status.service'),
};
