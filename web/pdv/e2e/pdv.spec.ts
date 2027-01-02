import type { Page } from '@playwright/test';
import { Erp, PDV, Store, enter, expect, test, toast } from '../../../tests/e2e/base';

const field = (page: Page) => page.getByRole('combobox', { name: 'Produto' });

const total = (page: Page) => page.locator('app-ticket').getByTestId('total');

const scan = async (page: Page, text: string) => {
  await field(page).fill(text);
  await field(page).press('Enter');
};

async function ready(page: Page, erp: Erp): Promise<Store> {
  const store = await erp.store();
  await erp.openRegister(store);
  await enter(page, store, `${PDV}/`);
  await expect(field(page)).toBeFocused();
  return store;
}

test('um dia de caixa: abre, vende, recebe com troco, faz sangria e fecha com diferença', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const cola = await erp.product(store, 'Cola', { price: 9.9, stock: 20, cost: 5 });
  const queijo = await erp.product(store, 'Queijo', { price: 45, stock: 10, cost: 28, type: 'Kg' });
  // O caixa completo: informa a abertura e conta no fechamento.
  await erp.options(store, true, true);
  await enter(page, store, `${PDV}/`);

  await page.getByTestId('abertura').fill('10000');
  await page.getByRole('button', { name: 'Abrir caixa com R$ 100,00' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  await expect(field(page)).toBeFocused();

  await scan(page, cola.barcode);
  await expect(total(page)).toHaveText('R$ 9,90');
  await scan(page, `2*${cola.barcode}`);
  await expect(total(page)).toHaveText('R$ 29,70');

  // Produto por quilo, achado pelo nome, pede o peso.
  await field(page).fill(queijo.name);
  await expect(page.getByRole('option', { name: queijo.name })).toBeVisible();
  await field(page).press('Enter');
  await page.getByTestId('peso').fill('0,5');
  await page.getByTestId('peso').press('Enter');
  await expect(total(page)).toHaveText('R$ 52,20');
  await expect(field(page)).toBeFocused();

  await page
    .locator('app-ticket')
    .getByRole('button', { name: new RegExp(`^${cola.name}`) })
    .click();
  await page.getByRole('button', { name: `Alterar ${cola.name}` }).click();
  await page.getByTestId('desconto').fill('070');
  await page.getByRole('button', { name: 'Salvar item' }).click();
  await expect(total(page)).toHaveText('R$ 51,50');

  // Recarregar não perde a venda.
  await page.reload();
  await expect(total(page)).toHaveText('R$ 51,50');

  await page.keyboard.press('F4');
  await page.getByRole('button', { name: 'Dividir pagamento' }).click();
  const dialog = page.getByRole('dialog', { name: 'Receber', exact: true });
  await expect(dialog.getByTestId('concluir')).toBeDisabled();
  await dialog.getByRole('button', { name: 'Pix' }).click();
  await dialog.getByTestId('valor-pago').fill('2000');
  await dialog.getByRole('button', { name: 'Adicionar' }).click();
  await expect(dialog.getByTestId('total')).toHaveText('R$ 31,50');
  await dialog.getByRole('button', { name: 'Dinheiro' }).click();
  await dialog.getByTestId('valor-pago').fill('5000');
  await dialog.getByTestId('valor-pago').press('Enter');
  await expect(dialog.getByTestId('total')).toHaveText('R$ 18,50');
  await dialog.getByTestId('concluir').click();

  const receipt = page.getByRole('dialog', { name: 'Venda concluída' });
  await expect(receipt.getByTestId('total')).toHaveText('R$ 18,50');
  await expect(receipt.getByText('Sem valor fiscal')).toBeVisible();
  await receipt.getByTestId('nova-venda').click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  expect(await erp.stock(store, cola)).toBe(17);
  expect(await erp.stock(store, queijo)).toBe(9.5);

  await page.getByRole('button', { name: 'Sangria' }).click();
  await page.getByTestId('valor-movimento').fill('5000');
  await page.getByLabel('Motivo').fill('Cofre');
  await page.getByRole('button', { name: 'Registrar sangria' }).click();
  await toast(page, 'Sangria registrada.');

  // Esperado em dinheiro: 100 + 31,50 - 50 = 81,50. Contado: 80.
  await page.getByRole('link', { name: 'Fechar caixa' }).click();
  await expect(page.getByText('81,50')).toHaveCount(0);
  await page.getByTestId('contado-Cash').fill('8000');
  await page.getByTestId('contado-Pix').fill('2000');
  await page.getByRole('button', { name: 'Fechar caixa' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  await expect(page.getByText('Faltaram R$ 1,50')).toBeVisible();
  await expect(page.getByTestId('diferenca')).toHaveText('-R$ 1,50');
  await page.getByRole('button', { name: 'Abrir novo caixa' }).click();
  await expect(page.getByRole('heading', { name: 'Abrir o caixa' })).toBeVisible();
});

test('leitor rápido: dez leituras seguidas entram todas, na ordem', async ({ page, erp }) => {
  const store = await ready(page, erp);
  const a = await erp.product(store, 'Bala', { price: 1, stock: 50 });
  const b = await erp.product(store, 'Goma', { price: 2, stock: 50 });
  for (let i = 0; i < 10; i++) {
    await page.keyboard.type(i % 2 ? b.barcode : a.barcode);
    await page.keyboard.press('Enter');
  }
  await expect(total(page)).toHaveText('R$ 15,00');
  await expect(page.getByTestId('itens')).toHaveText('2');
});

test('no navegador, Imprimir abre a impressão do próprio navegador', async ({ page, erp }) => {
  const store = await ready(page, erp);
  const item = await erp.product(store, 'Feijão', { price: 8, stock: 5 });
  await page.evaluate(() => (window.print = () => (document.body.dataset['printed'] = 'sim')));
  await scan(page, item.barcode);
  await expect(total(page)).toHaveText('R$ 8,00');
  await page.keyboard.press('F4');
  await page.getByRole('dialog').getByTestId('exato').click();
  const done = page.getByRole('dialog', { name: 'Venda concluída' });
  await done.getByRole('button', { name: 'Imprimir' }).click();
  await expect(page.locator('body')).toHaveAttribute('data-printed', 'sim');
});

test('deixa em espera, atende outro cliente e retoma', async ({ page, erp }) => {
  const store = await ready(page, erp);
  const item = await erp.product(store, 'Arroz', { price: 25, stock: 5 });
  await scan(page, item.barcode);
  await expect(total(page)).toHaveText('R$ 25,00');
  await page.keyboard.press('F8');
  await expect(total(page)).toHaveText('R$ 0,00');
  await scan(page, `2*${item.barcode}`);
  await expect(total(page)).toHaveText('R$ 50,00');
  await page.keyboard.press('F8');
  await page.getByRole('button', { name: 'Vendas em espera (2)' }).click();
  await page
    .getByRole('dialog')
    .getByRole('listitem')
    .filter({ hasText: 'R$ 25,00' })
    .getByRole('button', { name: 'Retomar' })
    .click();
  await expect(total(page)).toHaveText('R$ 25,00');

  await page.getByRole('button', { name: 'Cancelar venda' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Cancelar venda' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Vendas em espera (1)' })).toBeVisible();
});

test('avisa código desconhecido, produto sem preço e estoque insuficiente sem perder a venda', async ({
  page,
  erp,
}) => {
  const store = await ready(page, erp);
  const semPreco = await erp.product(store, 'Sem preço');
  const pouco = await erp.product(store, 'Pouco', { price: 10, stock: 1 });
  await scan(page, '99999999');
  await toast(page, /99999999: Produto não encontrado/);
  await scan(page, semPreco.barcode);
  await toast(page, /preço/);
  await scan(page, `3*${pouco.barcode}`);
  await expect(total(page)).toHaveText('R$ 30,00');

  await page.getByTestId('receber-Pix').click();
  const dialog = page.getByRole('dialog', { name: 'Receber em Pix' });
  await dialog.getByTestId('concluir').click();
  await toast(page, /Estoque insuficiente/);
  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  await page.getByRole('button', { name: `Remover ${pouco.name}` }).click();
  await expect(total(page)).toHaveText('R$ 0,00');
});

test('devolve um item com reembolso e cancela outra venda', async ({ page, erp }) => {
  const store = await ready(page, erp);
  const item = await erp.product(store, 'Leite', { price: 6, stock: 10 });
  const first = await erp.sale(store, item, 3);
  const second = await erp.sale(store, item, 2);
  await page.getByRole('link', { name: 'Histórico' }).click();

  await page.getByRole('link', { name: `Venda ${first.id}`, exact: true }).click();
  const dialog = page.getByRole('dialog', { name: `Venda ${first.id}` });
  await dialog.getByRole('button', { name: 'Devolver itens' }).click();
  await dialog.getByLabel(`Quantidade de ${item.name}`).fill('1');
  await dialog.getByLabel('Motivo').fill('Vencido');
  await dialog.getByLabel('Volta ao estoque').uncheck();
  await dialog.getByRole('button', { name: 'Registrar devolução' }).click();
  await dialog.getByRole('button', { name: 'Aprovar e reembolsar R$ 6,00' }).click();
  await toast(page, 'Devolução aprovada e reembolsada.');
  await expect(dialog.getByRole('button', { name: 'Cancelar venda' })).toHaveCount(0);
  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  expect(await erp.stock(store, item)).toBe(5);

  await page.getByRole('link', { name: `Venda ${second.id}`, exact: true }).click();
  await page.getByRole('button', { name: 'Cancelar venda' }).click();
  const ask = page.getByRole('dialog', { name: `Cancelar a venda ${second.id}?` });
  await expect(ask.getByRole('button', { name: 'Cancelar venda' })).toBeDisabled();
  await ask.getByLabel('Motivo do cancelamento').fill('Cliente desistiu');
  await ask.getByRole('button', { name: 'Cancelar venda' }).click();
  await toast(page, 'Venda cancelada.');
  expect(await erp.stock(store, item)).toBe(7);
});

test('a entrada troca de operador e o PDV exige um escolhido', async ({ page, erp }) => {
  const store = await erp.store();
  await page.goto(`${PDV}/`);
  await expect(page).toHaveURL(/\/entrar$/);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await expect(page.getByLabel('Operador')).toContainText(store.userName);
  await page.getByRole('button', { name: 'Entrar' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  // Sair volta à entrada do próprio PDV, e o operador precisa ser escolhido de novo.
  await page.getByRole('button', { name: 'Sair do PDV' }).click();
  await expect(page).toHaveURL(`${PDV}/entrar`);
  await page.goto(`${PDV}/`);
  await expect(page).toHaveURL(`${PDV}/entrar`);
});

test('trocar de operador no meio da venda não perde a venda de ninguém', async ({ page, erp }) => {
  const first = await erp.store();
  const second = await erp.send('post', 'user', {
    name: `Segundo ${first.code}`,
    login: `seg${first.code}`,
    password: 'senha-de-teste',
    companies: [{ companyId: first.companyId, roleId: first.roleId }],
  });
  await erp.openRegister(first);
  await erp.openRegister({ ...first, userId: second.id });
  const item = await erp.product(first, 'Feijão', { price: 8, stock: 10 });

  const choose = async (name: string) => {
    await page.getByLabel('Loja').selectOption({ label: first.companyName });
    await page.getByLabel('Operador').selectOption({ label: name });
    await page.getByRole('button', { name: 'Entrar' }).click();
  };
  await page.goto(`${PDV}/`);
  await choose(first.userName);
  await scan(page, item.barcode);
  await expect(total(page)).toHaveText('R$ 8,00');

  await page.getByRole('button', { name: 'Sair do PDV' }).click();
  await choose(`Segundo ${first.code}`);
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();

  await page.getByRole('button', { name: 'Sair do PDV' }).click();
  await choose(first.userName);
  await expect(total(page)).toHaveText('R$ 8,00');
});

test('mostra erro e permite tentar de novo quando a rede cai', async ({ page, erp }) => {
  const store = await erp.store();
  await page.route('**/api/CashSession/current*', (route) => route.abort());
  await enter(page, store, `${PDV}/`);
  await expect(page.getByRole('alert')).toContainText('Sem conexão com o servidor');
  await page.unroute('**/api/CashSession/current*');
  await page.getByRole('button', { name: 'Tentar de novo' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
});

test('vende tocando nos produtos da prateleira, por departamento', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const department = await erp.send('post', 'category', { name: `Padaria ${store.code}` });
  const pao = await erp.product(store, 'Pão', { price: 1.5, stock: 50 });
  const semPreco = await erp.product(store, 'Novidade');
  for (const item of [pao, semPreco])
    await erp.send('put', `product/${item.id}/category`, { categoryId: department.id });
  await enter(page, store, `${PDV}/`);

  await page.getByRole('button', { name: `Padaria ${store.code}`, exact: true }).click();
  const shelf = page.locator('app-shelf');
  await expect(shelf.getByRole('button', { name: semPreco.name })).toBeDisabled();
  for (let i = 0; i < 3; i++) await shelf.getByRole('button', { name: pao.name }).click();
  await expect(total(page)).toHaveText('R$ 4,50');
  await expect(field(page)).toBeFocused();

  await page.getByRole('button', { name: `Alterar ${pao.name}` }).click();
  await page.getByRole('button', { name: 'Aumentar' }).click();
  await page.getByRole('button', { name: 'Salvar item' }).click();
  await expect(total(page)).toHaveText('R$ 6,00');
});

test('no celular alterna entre produtos e venda', async ({ page, erp }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const store = await ready(page, erp);
  const item = await erp.product(store, 'Suco', { price: 8, stock: 5 });
  await scan(page, item.barcode);
  await expect(page.getByRole('button', { name: /Ver venda \(1\)/ })).toContainText('R$ 8,00');
  await expect(page.locator('app-ticket')).toBeHidden();
  await page.getByRole('button', { name: /Ver venda/ }).click();
  await expect(page.getByTestId('receber-Cash')).toBeVisible();
  await page.getByRole('button', { name: 'Voltar aos produtos' }).click();
  await expect(field(page)).toBeVisible();
});
