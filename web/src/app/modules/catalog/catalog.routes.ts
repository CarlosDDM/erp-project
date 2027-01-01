import type { Routes } from '@angular/router';
import { CategoriesService } from './categories.service';
import { PricingService } from './pricing.service';
import { ProductsService } from './products.service';

export default [
  {
    path: '',
    providers: [ProductsService, CategoriesService, PricingService],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'produtos' },
      {
        path: 'produtos',
        title: 'Produtos',
        loadComponent: () => import('./products').then((m) => m.Products),
      },
      {
        path: 'produtos/:id',
        title: 'Produto',
        loadComponent: () => import('./product-form').then((m) => m.ProductForm),
      },
      {
        path: 'categorias',
        title: 'Categorias',
        loadComponent: () => import('./categories').then((m) => m.Categories),
      },
      {
        path: 'precos',
        title: 'Preços e markup',
        loadComponent: () => import('./pricing').then((m) => m.Pricing),
      },
    ],
  },
] satisfies Routes;
