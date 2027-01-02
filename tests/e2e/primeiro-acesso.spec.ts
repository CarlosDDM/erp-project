import { PDV, expect, test } from './base';

test('sem nenhuma loja, a entrada cadastra a primeira e mostra os módulos', async ({ page }) => {
  // O PDV não cadastra nada: sem loja, ele manda ao Gerencial.
  await page.goto(`${PDV}/`);
  await expect(page).toHaveURL(`${PDV}/entrar`);
  await expect(page.getByText('Ainda não há loja ou operador cadastrado.')).toBeVisible();
  await expect(page.getByText('Cadastre no Gerencial')).toBeVisible();

  await page.goto('/');
  await expect(page).toHaveURL(/\/entrar$/);
  await expect(page.getByRole('heading', { name: 'Cadastre a primeira loja' })).toBeVisible();

  const save = page.getByRole('button', { name: 'Criar loja e entrar' });
  await expect(save).toBeDisabled();
  await page.getByLabel('Nome da loja').fill('Primeira Loja');
  await page.getByLabel('Seu nome').fill('Dona da Loja');
  await page.getByLabel('Login').fill('dona');
  await page.getByLabel('Senha').fill('senha-de-teste');
  await save.click();

  await expect(page).toHaveURL(/\/inicio$/);
  await expect(page.getByRole('heading', { name: 'Módulos' })).toBeVisible();
  // Banco vazio: orienta os primeiros passos em vez de mostrar números zerados.
  await expect(page.getByRole('heading', { name: 'Primeiros passos' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Cadastrar produto' })).toBeVisible();
  await expect(page.getByText('R$ 0,00')).toHaveCount(0);
  await page.reload();
  await expect(page.getByText('Dona da Loja')).toBeVisible();
});
