import type { Page } from '@playwright/test';
import { Erp, Store, expect } from '../base';

// O caixa com cada combinação de "pedir o dinheiro ao abrir" e "contar ao fechar".

export const field = (page: Page) => page.getByRole('combobox', { name: 'Produto' });

export const total = (page: Page) => page.locator('app-ticket').getByTestId('total');

export interface Session {
  id: number;
  status: string;
  openingKnown: boolean;
  countsOnClose: boolean;
  totalDifference: number | null;
}

export const sessions = (erp: Erp, store: Store) =>
  erp.send<{ totalCount: number; items: Session[] }>(
    'get',
    `cashsession?companyId=${store.companyId}`,
  );

/** Uma venda de R$ 10,00 em dinheiro, recebida com a nota de R$ 20,00. */
export async function sellCash(page: Page, barcode: string): Promise<void> {
  await field(page).fill(barcode);
  await field(page).press('Enter');
  await expect(total(page)).toHaveText('R$ 10,00');
  await page.keyboard.press('F4');
  await page.getByRole('button', { name: /R\$ 20,00.*troco R\$ 10,00/ }).click();
  await page.getByTestId('nova-venda').click();
}

export async function close(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Fechar caixa' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa fechado' })).toBeVisible();
}
