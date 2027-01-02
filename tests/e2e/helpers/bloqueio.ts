import type { Page } from '@playwright/test';
import { Erp, Item, Store, expect } from '../base';

// Os nomes começam com "AA" para aparecerem na primeira página da prateleira, ordenada por nome.
export const notice = (page: Page, text: string) =>
  expect(page.getByRole('alert').filter({ hasText: text })).toBeVisible();

export const total = (page: Page) => page.getByTestId('total');

export const onShelf = (page: Page, item: Item) =>
  page.locator('app-shelf').getByRole('button', { name: new RegExp(item.name) });

export const scan = async (page: Page, text: string) => {
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await field.fill(text);
  await field.press('Enter');
};

export const block = (
  erp: Erp,
  store: Store,
  item: Item,
  type: 'Sale' | 'StockEntry',
  companyIds?: number[],
  reason?: string,
) =>
  erp.send('put', `product/${item.id}/blocks/${type}`, {
    allCompanies: !companyIds,
    companyIds: companyIds ?? [],
    reason: reason ?? null,
    userId: store.userId,
  });
