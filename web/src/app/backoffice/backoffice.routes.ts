import { Routes } from '@angular/router';
import { BACKOFFICE_SERVICES } from './services';
import { BackofficeLayout } from './layout/backoffice-layout';

export default [
  {
    path: '',
    component: BackofficeLayout,
    providers: [BACKOFFICE_SERVICES],
    children: [
      {
        path: '',
        title: 'Resumo',
        loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'vendas',
        title: 'Vendas',
        loadComponent: () => import('./sales/orders').then((m) => m.Orders),
      },
      {
        path: 'devolucoes',
        title: 'Devoluções',
        loadComponent: () => import('./sales/returns').then((m) => m.Returns),
      },
      {
        path: 'caixas',
        title: 'Caixas',
        loadComponent: () => import('./sales/registers').then((m) => m.Registers),
      },
      {
        path: 'relatorios',
        title: 'Relatórios',
        loadComponent: () => import('./reports/reports').then((m) => m.Reports),
      },
      {
        path: 'produtos',
        title: 'Produtos',
        loadComponent: () => import('./catalog/products').then((m) => m.Products),
      },
      {
        path: 'produtos/:id',
        title: 'Produto',
        loadComponent: () => import('./catalog/product-form').then((m) => m.ProductForm),
      },
      {
        path: 'categorias',
        title: 'Categorias',
        loadComponent: () => import('./catalog/categories').then((m) => m.Categories),
      },
      {
        path: 'precos',
        title: 'Preços e markup',
        loadComponent: () => import('./catalog/pricing').then((m) => m.Pricing),
      },
      {
        path: 'estoque',
        title: 'Estoque',
        loadComponent: () => import('./stock/stock').then((m) => m.Stock),
      },
      {
        path: 'compras',
        title: 'Compras',
        loadComponent: () => import('./stock/purchases').then((m) => m.Purchases),
      },
      {
        path: 'compras/nova',
        title: 'Registrar compra',
        loadComponent: () => import('./stock/purchase-form').then((m) => m.PurchaseForm),
      },
      {
        path: 'transferencias',
        title: 'Transferências',
        loadComponent: () => import('./stock/transfers').then((m) => m.Transfers),
      },
      {
        path: 'fornecedores',
        title: 'Fornecedores',
        loadComponent: () => import('./stock/suppliers').then((m) => m.Suppliers),
      },
      {
        path: 'empresas',
        title: 'Lojas',
        loadComponent: () => import('./registry/companies').then((m) => m.Companies),
      },
      {
        path: 'usuarios',
        title: 'Usuários',
        loadComponent: () => import('./registry/users').then((m) => m.Users),
      },
      {
        path: 'perfis',
        title: 'Perfis',
        loadComponent: () => import('./registry/roles').then((m) => m.Roles),
      },
    ],
  },
] satisfies Routes;
