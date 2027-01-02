import { Erp, Store } from '../base';

export const code = () => String(1e12 + Math.floor(Math.random() * 8e12));

export const revenue = async (erp: Erp, store: Store) => {
  const report = await erp.send<{ total: { revenue: number; quantity: number; netCost: number } }>(
    'get',
    `report/sales?companyId=${store.companyId}&groupBy=Product`,
  );
  return report.total;
};
