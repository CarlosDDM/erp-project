import type { Body, Method, Query, Result } from './api';

/**
 * O código comum não conhece o schema de nenhuma API: declara, no formato dele, só os caminhos e os campos
 * que usa. Cada projeto confere o próprio schema contra esses contratos, e a compilação quebra se a API
 * dele deixar de atender.
 */
export interface Endpoint<Response, Request = never, Filters = never, Params = never> {
  // Sem parâmetro no endereço, `path` não existe, como no schema gerado.
  parameters: [Params] extends [never]
    ? { query?: Filters; path?: never }
    : { query?: Filters; path: Params };
  requestBody?: { content: { 'application/json': Request } };
  responses: { 200: { content: { 'application/json': Response } } };
}

/** Uma página de uma lista. */
export interface Page<T> {
  items: T[];
  totalCount: number;
}

/** O que a API responde precisa ter o que é lido; o que é enviado precisa ser aceito por ela. */
type Check<Real, Used> = [Result<Real>] extends [Result<Used>]
  ? [Body<Used>] extends [Body<Real>]
    ? [Query<Used>] extends [Query<Real>]
      ? // Um filtro que a API não tem passaria calado: os nomes também são conferidos.
        Exclude<keyof Query<Used>, keyof Query<Real>> extends never
        ? never
        : 'filtro que a API não tem'
      : 'filtro'
    : 'envio'
  : 'resposta';

type Problems<Real, Used> = {
  [P in keyof Used]: {
    [M in keyof Used[P] & Method]: P extends keyof Real
      ? M extends keyof Real[P]
        ? [Check<Real[P][M], Used[P][M]>] extends [never]
          ? never
          : [P, M, Check<Real[P][M], Used[P][M]>]
        : [P, M, 'falta o método']
      : [P, M, 'falta o caminho'];
  }[keyof Used[P] & Method];
}[keyof Used];

/** `never` quando o schema atende o contrato; senão, diz o caminho, o método e o que não bate. */
export type Missing<Schema, Contract> = Problems<Schema, Contract>;
/** Só aceita `never`: `Conforms<Missing<paths, Contrato>>`. */
export type Conforms<T extends never> = T;
