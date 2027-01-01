import { Routes } from '@angular/router';
import { CloseRegister } from './close-register';
import { PdvLayout } from './pdv-layout';
import { PdvSales } from './pdv-sales';
import { Sale } from './sale';

export default [
  {
    path: '',
    component: PdvLayout,
    children: [
      { path: '', component: Sale, title: 'PDV' },
      { path: 'vendas', component: PdvSales, title: 'Vendas do PDV' },
      { path: 'fechar', component: CloseRegister, title: 'Fechar caixa' },
    ],
  },
] satisfies Routes;
