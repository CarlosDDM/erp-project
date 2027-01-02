import { Erp, Store } from '../base';

export const sales = async (erp: Erp, store: Store) =>
  (
    await erp.send<{ totalCount: number }>(
      'get',
      `order?companyId=${store.companyId}&status=Approved`,
    )
  ).totalCount;
