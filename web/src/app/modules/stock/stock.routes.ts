import type { Routes } from '@angular/router';
import { PurchasesService } from './purchases.service';
import { ReceiptsService } from './receipts.service';
import { StockService } from './stock.service';
import { SuppliersService } from './suppliers.service';
import { TransfersService } from './transfers.service';

export default [
  {
    path: '',
    providers: [
      StockService,
      PurchasesService,
      ReceiptsService,
      TransfersService,
      SuppliersService,
    ],
    children: [
      { path: '', title: 'Estoque', loadComponent: () => import('./stock').then((m) => m.Stock) },
      {
        path: 'entradas',
        title: 'Entradas',
        loadComponent: () => import('./receipts').then((m) => m.Receipts),
      },
      {
        path: 'entradas/nova',
        title: 'Nova entrada',
        loadComponent: () => import('./receipt-page').then((m) => m.ReceiptPage),
      },
      {
        path: 'entradas/:id',
        title: 'Entrada',
        loadComponent: () => import('./receipt-page').then((m) => m.ReceiptPage),
      },
      // O endereço antigo continua valendo.
      { path: 'compras', redirectTo: 'entradas' },
      { path: 'compras/nova', redirectTo: 'entradas/nova' },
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
