import type { Routes } from '@angular/router';
import { ChannelsService } from './channels/channels.service';
import { InboundService } from './orders/inbound.service';

export default [
  {
    path: '',
    providers: [InboundService, ChannelsService],
    children: [
      {
        path: '',
        title: 'Pedidos recebidos',
        loadComponent: () => import('./orders/inbound-orders').then((m) => m.InboundOrders),
      },
      {
        path: 'canais',
        title: 'Canais',
        loadComponent: () => import('./channels/channels').then((m) => m.Channels),
      },
    ],
  },
] satisfies Routes;
