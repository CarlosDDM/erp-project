import type { Routes } from '@angular/router';
import { ChannelsService } from './channels.service';
import { InboundService } from './inbound.service';

export default [
  {
    path: '',
    providers: [InboundService, ChannelsService],
    children: [
      {
        path: '',
        title: 'Pedidos recebidos',
        loadComponent: () => import('./inbound-orders').then((m) => m.InboundOrders),
      },
      {
        path: 'canais',
        title: 'Canais',
        loadComponent: () => import('./channels').then((m) => m.Channels),
      },
    ],
  },
] satisfies Routes;
