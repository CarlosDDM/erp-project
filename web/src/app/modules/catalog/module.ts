import type { AppModule } from '../../core/modules';

export const catalogModule: AppModule = {
  id: 'catalog',
  path: 'catalogo',
  name: 'Catálogo',
  description: 'Produtos, categorias, preços e markup',
  icon: 'product',
  color: '#ffe98a',
  links: [
    { path: 'produtos', label: 'Produtos', icon: 'product' },
    { path: 'categorias', label: 'Categorias', icon: 'category' },
    { path: 'precos', label: 'Preços e markup', icon: 'price' },
  ],
  load: () => import('./catalog.routes'),
};
