import type { Routes } from '@angular/router';
import { PurchasesService } from './purchases.service';
import { StockService } from './stock.service';
import { SuppliersService } from './suppliers.service';
import { TransfersService } from './transfers.service';

export default [
  {
    path: '',
    providers: [StockService, PurchasesService, TransfersService, SuppliersService],
    children: [
      { path: '', title: 'Estoque', loadComponent: () => import('./stock').then((m) => m.Stock) },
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
    ],
  },
] satisfies Routes;
