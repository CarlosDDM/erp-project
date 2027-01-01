import type { AppModule } from '../core/modules';

/** O PDV roda em outro serviço: o Gerencial só mostra o bloco que leva até ele. */
export const pdvModule: AppModule = {
  id: 'pdv',
  path: 'pdv',
  name: 'PDV',
  description: 'Vender, receber e fechar o caixa',
  icon: 'register',
  links: [],
  app: 'pdv',
  status: () => import('./pdv-status.service'),
};
