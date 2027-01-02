import type { AppModule } from '@erp/comum/core/modules';

export const catalogModule: AppModule = {
  id: 'catalog',
  path: 'catalogo',
  name: 'Catálogo',
  description: 'Produtos, fotos, categorias e bloqueios',
  icon: 'catalog',
  links: [
    { path: 'produtos', label: 'Produtos' },
    { path: 'categorias', label: 'Categorias' },
  ],
  load: () => import('./catalog.routes'),
  status: () => import('./module-status.service'),
  todos: () => import('./module-todos.service'),
};
