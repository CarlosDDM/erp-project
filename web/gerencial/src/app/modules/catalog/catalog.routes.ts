import type { Routes } from '@angular/router';
import { CategoriesService } from './categories/categories.service';
import { ProductsService } from './products/products.service';

export default [
  {
    path: '',
    providers: [ProductsService, CategoriesService],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'produtos' },
      {
        path: 'produtos',
        title: 'Produtos',
        loadComponent: () => import('./products/products').then((m) => m.Products),
      },
      {
        path: 'produtos/:id',
        title: 'Produto',
        loadComponent: () => import('./products/product-form').then((m) => m.ProductForm),
      },
      {
        path: 'categorias',
        title: 'Categorias',
        loadComponent: () => import('./categories/categories').then((m) => m.Categories),
      },
    ],
  },
] satisfies Routes;
