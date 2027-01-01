import { Routes } from '@angular/router';
import { AdminLayout } from './admin-layout';

export default [
  {
    path: '',
    component: AdminLayout,
    children: [
      { path: '', title: 'Resumo', loadComponent: () => import('./home').then((m) => m.Home) },
      {
        path: 'vendas',
        title: 'Vendas',
        loadComponent: () => import('./orders').then((m) => m.Orders),
      },
      {
        path: 'devolucoes',
        title: 'Devoluções',
        loadComponent: () => import('./returns').then((m) => m.Returns),
      },
      {
        path: 'caixas',
        title: 'Caixas',
        loadComponent: () => import('./registers').then((m) => m.Registers),
      },
      {
        path: 'relatorios',
        title: 'Relatórios',
        loadComponent: () => import('./reports').then((m) => m.Reports),
      },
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
      {
        path: 'estoque',
        title: 'Estoque',
        loadComponent: () => import('./stock').then((m) => m.Stock),
      },
      {
        path: 'compras',
        title: 'Compras',
        loadComponent: () => import('./purchases').then((m) => m.Purchases),
      },
      {
        path: 'compras/nova',
        title: 'Registrar compra',
        loadComponent: () => import('./purchase-form').then((m) => m.PurchaseForm),
      },
      {
        path: 'transferencias',
        title: 'Transferências',
        loadComponent: () => import('./transfers').then((m) => m.Transfers),
      },
      {
        path: 'fornecedores',
        title: 'Fornecedores',
        loadComponent: () => import('./suppliers').then((m) => m.Suppliers),
      },
      {
        path: 'empresas',
        title: 'Lojas',
        loadComponent: () => import('./companies').then((m) => m.Companies),
      },
      {
        path: 'usuarios',
        title: 'Usuários',
        loadComponent: () => import('./users').then((m) => m.Users),
      },
      {
        path: 'perfis',
        title: 'Perfis',
        loadComponent: () => import('./roles').then((m) => m.Roles),
      },
    ],
  },
] satisfies Routes;
