import { expect, test } from './base';

test('sem nenhuma loja, a entrada cadastra a primeira e mostra os módulos', async ({ page }) => {
  await page.goto('/');
  await expect(page).toHaveURL(/\/entrar$/);
  await expect(page.getByRole('heading', { name: 'Cadastre a primeira loja' })).toBeVisible();

  const save = page.getByRole('button', { name: 'Criar loja e entrar' });
  await expect(save).toBeDisabled();
  await page.getByLabel('Nome da loja').fill('Primeira Loja');
  await page.getByLabel('Seu nome').fill('Dona da Loja');
  await page.getByLabel('Usuário').fill('dona');
  await page.getByLabel('Senha').fill('senha-de-teste');
  await save.click();

  await expect(page).toHaveURL(/\/inicio$/);
  await expect(page.getByRole('heading', { name: 'O que você vai fazer?' })).toBeVisible();
  await page.reload();
  await expect(page.getByText('Dona da Loja')).toBeVisible();
});
