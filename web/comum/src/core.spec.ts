import { HttpErrorResponse } from '@angular/common/http';
import { parseEntry } from './catalog/entry';
import { ApiError, buildUrl, cleanQuery } from './core/api';
import { toInstants } from './core/dates';
import { parseNumber } from './ui/number-input';

describe('leitura de produto', () => {
  it.each([
    ['789', null, '789'],
    ['3*789', 3, '789'],
    [' 0,5 * queijo ', 0.5, 'queijo'],
    ['1,2345*x', null, '1,2345*x'],
    ['', null, ''],
  ])('%s', (text, quantity, term) => {
    expect(parseEntry(text as string)).toEqual({ quantity, term });
  });
});

describe('número digitado', () => {
  it.each([
    ['1,5', 1.5],
    ['1.5', 1.5],
    ['1,', 1],
    ['0,001', 0.001],
    ['1,2345', null],
    ['abc', null],
    ['', null],
    ['1,2,3', null],
  ])('%s', (text, value) => {
    expect(parseNumber(text as string, 3)).toBe(value);
  });
});

describe('endereço da API', () => {
  it('troca os parâmetros e recusa a falta deles', () => {
    expect(buildUrl('/api/X/{id}/y/{b}', { id: 1, b: 'a/b' })).toBe('/api/X/1/y/a%2Fb');
    expect(() => buildUrl('/api/X/{id}')).toThrow();
  });
  it('descarta filtros vazios, mas mantém zero e falso', () => {
    expect(cleanQuery({ a: null, b: undefined, c: '', d: 0, e: false })).toEqual({
      d: '0',
      e: 'false',
    });
  });
});

it('erro da API vira mensagem para a tela', () => {
  const from = (status: number, error: unknown) =>
    ApiError.from(new HttpErrorResponse({ status, error })).text;
  expect(from(409, { message: 'Já existe.' })).toBe('Já existe.');
  expect(from(400, { message: 'Falha.', errors: ['Nome obrigatório.', 'Preço inválido.'] })).toBe(
    'Nome obrigatório. Preço inválido.',
  );
  expect(from(0, null)).toContain('Sem conexão');
  expect(from(500, '<html>')).toBe('Não foi possível concluir a operação.');
});

it('o período inclui o último dia inteiro', () => {
  const { From, To } = toInstants({ from: '2026-12-01', to: '2026-12-01' });
  expect(new Date(To!).getTime() - new Date(From!).getTime()).toBe(86_399_999);
});
