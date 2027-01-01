import type { AppModule } from '../../core/modules';

export const salesModule: AppModule = {
  id: 'sales',
  path: 'vendas',
  name: 'Vendas',
  description: 'Vendas feitas, devoluções e conferência de caixas',
  icon: 'sale',
  color: '#c9d3ff',
  links: [
    { path: '', label: 'Vendas', icon: 'sale' },
    { path: 'devolucoes', label: 'Devoluções', icon: 'return' },
    { path: 'caixas', label: 'Caixas', icon: 'register' },
  ],
  load: () => import('./sales.routes'),
  status: () => import('./module-status.service'),
};
