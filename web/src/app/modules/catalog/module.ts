import type { AppModule } from '../../core/modules';

export const catalogModule: AppModule = {
  id: 'catalog',
  path: 'catalogo',
  name: 'Catálogo',
  description: 'Produtos, fotos e categorias',
  icon: 'product',
  color: '#ffe98a',
  links: [
    { path: 'produtos', label: 'Produtos', icon: 'product' },
    { path: 'categorias', label: 'Categorias', icon: 'category' },
  ],
  load: () => import('./catalog.routes'),
  status: () => import('./module-status.service'),
};
