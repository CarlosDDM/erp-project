import type { AppModule } from '../../core/modules';

export const pdvModule: AppModule = {
  id: 'pdv',
  path: 'pdv',
  name: 'PDV',
  description: 'Vender, receber e fechar o caixa',
  icon: 'register',
  color: '#ffc9c4',
  links: [],
  ownLayout: true,
  load: () => import('./pdv.routes'),
  status: () => import('./module-status.service'),
};
