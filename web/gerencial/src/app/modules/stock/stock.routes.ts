import type { Routes } from '@angular/router';
import { PurchasesService } from './receipts/purchases.service';
import { ReceiptsService } from './receipts/receipts.service';
import { StockService } from './balances/stock.service';
import { SuppliersService } from './suppliers/suppliers.service';
import { TransfersService } from './transfers/transfers.service';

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
      {
        path: '',
        title: 'Estoque',
        loadComponent: () => import('./balances/stock').then((m) => m.Stock),
      },
      {
        path: 'entradas',
        title: 'Entradas',
        loadComponent: () => import('./receipts/receipts').then((m) => m.Receipts),
      },
      {
        path: 'entradas/nova',
        title: 'Nova entrada',
        loadComponent: () => import('./receipts/receipt-page').then((m) => m.ReceiptPage),
      },
      {
        path: 'entradas/:id',
        title: 'Entrada',
        loadComponent: () => import('./receipts/receipt-page').then((m) => m.ReceiptPage),
      },
      // O endereço antigo continua valendo.
      { path: 'compras', redirectTo: 'entradas' },
      { path: 'compras/nova', redirectTo: 'entradas/nova' },
      {
        path: 'transferencias',
        title: 'Transferências',
        loadComponent: () => import('./transfers/transfers').then((m) => m.Transfers),
      },
      {
        path: 'fornecedores',
        title: 'Fornecedores',
        loadComponent: () => import('./suppliers/suppliers').then((m) => m.Suppliers),
      },
    ],
  },
] satisfies Routes;
