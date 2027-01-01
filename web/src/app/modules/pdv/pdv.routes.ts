import { Routes } from '@angular/router';
import { PDV_SERVICES } from './services';
import { CloseRegister } from './pages/close-register';
import { PdvLayout } from './layout/pdv-layout';
import { PdvSales } from './pages/pdv-sales';
import { Sale } from './pages/sale';

export default [
  {
    path: '',
    component: PdvLayout,
    providers: [PDV_SERVICES],
    children: [
      { path: '', component: Sale, title: 'PDV' },
      { path: 'vendas', component: PdvSales, title: 'Vendas do PDV' },
      { path: 'fechar', component: CloseRegister, title: 'Fechar caixa' },
    ],
  },
] satisfies Routes;
