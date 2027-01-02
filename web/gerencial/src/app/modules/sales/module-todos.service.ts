import { map } from 'rxjs';
import type { Todo } from '@erp/comum/core/modules';
import { RANK } from '../../shared/todo/rules';
import status from './module-status.service';

export default () =>
  status().pipe(
    map((s): Todo[] =>
      s
        ? [
            {
              rank: RANK.devolution,
              title: `${s.count} ${s.label}`,
              note: 'O reembolso espera a aprovação',
              action: { label: 'Ver devoluções', link: ['/vendas/devolucoes'] },
            },
          ]
        : [],
    ),
  );
