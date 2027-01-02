import type { Page } from '@playwright/test';
import { Erp, Item } from '../base';

/** Uma loja com fornecedor e uma nota de dois produtos; o primeiro também em fardo. */
export async function setup(erp: Erp) {
  const store = await erp.store();
  const name = `Boa Vista ${store.code}`;
  const supplier = await erp.supplier(name);
  const arroz = await erp.product(store, 'Arroz', { price: 30 });
  const sabao = await erp.product(store, 'Sabao', { price: 12 });
  const packBarcode = `1${arroz.barcode}`.slice(0, 14);
  const pack = await erp.send('post', `product/${arroz.id}/packagings`, {
    name: 'Fardo',
    units: 6,
    barcode: packBarcode,
  });
  return {
    store,
    supplier: { id: supplier.id, name },
    arroz,
    sabao,
    pack: { id: pack.id, barcode: packBarcode },
  };
}

export type Data = Awaited<ReturnType<typeof setup>>;

export const note = (erp: Erp, d: Data, number = '4512', freight = 0) =>
  erp.receipt(
    d.store,
    d.supplier.id,
    [
      { productId: d.arroz.id, quantity: 4, unitPrice: 132, packagingId: d.pack.id },
      { productId: d.sabao.id, quantity: 30, unitPrice: 9 },
    ],
    { number, freight },
  );

export const count = (page: Page) => page.getByTestId('contado');

export const field = (page: Page) => page.getByLabel('Código ou nome do produto');

/** O leitor: digita onde o foco estiver e aperta Enter. */
export async function scan(page: Page, code: string): Promise<void> {
  await page.keyboard.type(code);
  await page.keyboard.press('Enter');
}

export const counted = async (erp: Erp, d: Data, receipt: number, item: Item) => {
  const note = await erp.send<{ items: { productId: number; counted: number }[] }>(
    'get',
    `counting/${receipt}`,
  );
  return note.items.find((i) => i.productId === item.id)?.counted ?? 0;
};
