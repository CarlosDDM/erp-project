import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable, TimeoutError, catchError, firstValueFrom, throwError, timeout } from 'rxjs';
import type { components, paths } from './schema';

/** Tipos do contrato da API: `Schema['OrderResponse']`. */
export type Schema = components['schemas'];

type Method = 'get' | 'post' | 'put' | 'patch' | 'delete';
type Operation<P extends keyof paths, M extends Method> = paths[P][M];
type PathsWith<M extends Method> = {
  [P in keyof paths]: [Operation<P, M>] extends [undefined] ? never : P;
}[keyof paths];

type Json<T> = T extends { content: { 'application/json': infer B } } ? B : never;
type Result<O> = O extends { responses: infer R }
  ? R extends { 200: infer A }
    ? Json<A>
    : R extends { 201: infer A }
      ? Json<A>
      : void
  : never;
type Body<O> = O extends { requestBody?: infer B } ? Json<NonNullable<B>> : never;
type Query<O> = O extends { parameters: { query?: infer Q } } ? NonNullable<Q> : never;
type PathParams<O> = O extends { parameters: { path: infer P } } ? { path: P } : { path?: never };

export type Options<O> = PathParams<O> & { query?: Query<O>; body?: Body<O> };
type Args<O> = O extends { parameters: { path: object } }
  ? [options: Options<O>]
  : [options?: Options<O>];

/** Envio e filtros de uma operação, para os serviços declararem seus parâmetros. */
export type BodyOf<M extends Method, P extends PathsWith<M>> = Body<Operation<P, M>>;
export type QueryOf<P extends PathsWith<'get'>> = Query<Operation<P, 'get'>>;

/** Quanto esperar a resposta, em milissegundos, antes de desistir. */
export interface Timeouts {
  read: number;
  write: number;
  upload: number;
}

/** O padrão é o do Gerencial, folgado para relatórios longos; o PDV, com o cliente esperando, usa menos. */
export const API_TIMEOUTS = new InjectionToken<Timeouts>('limites de tempo da API', {
  factory: () => ({ read: 180_000, write: 180_000, upload: 300_000 }),
});
export const PDV_TIMEOUTS: Timeouts = { read: 15_000, write: 20_000, upload: 300_000 };

/** Erro já traduzido em uma mensagem que pode ser mostrada na tela. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly details: string[] = [],
    readonly traceId?: string,
  ) {
    super(message);
  }

  static from(error: HttpErrorResponse): ApiError {
    const body = error.error as { message?: unknown; errors?: unknown; traceId?: unknown } | null;

    if (error.status === 0 || [502, 503, 504].includes(error.status))
      return new ApiError(
        error.status,
        'Sem conexão com o servidor. Confira a rede e tente de novo.',
      );

    const message =
      typeof body?.message === 'string' ? body.message : 'Não foi possível concluir a operação.';
    return new ApiError(
      error.status,
      message,
      Array.isArray(body?.errors) ? body.errors.map(String) : [],
      typeof body?.traceId === 'string' ? body.traceId : undefined,
    );
  }

  /** Os detalhes dizem o que corrigir; sem eles vale a mensagem geral. */
  get text(): string {
    const text = this.details.length ? this.details.join(' ') : this.message;
    // O código da API localiza o erro inesperado no log.
    return this.traceId ? `${text} Código para o suporte: ${this.traceId}` : text;
  }
}

/** Único acesso à API. Caminhos, filtros, envio e resposta são conferidos na compilação. */
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  private readonly timeouts = inject(API_TIMEOUTS);

  get<P extends PathsWith<'get'>>(
    path: P,
    ...args: Args<Operation<P, 'get'>>
  ): Observable<Result<Operation<P, 'get'>>> {
    return this.request('get', path, args[0]);
  }

  post<P extends PathsWith<'post'>>(
    path: P,
    ...args: Args<Operation<P, 'post'>>
  ): Promise<Result<Operation<P, 'post'>>> {
    return firstValueFrom(this.request('post', path, args[0]));
  }

  put<P extends PathsWith<'put'>>(
    path: P,
    ...args: Args<Operation<P, 'put'>>
  ): Promise<Result<Operation<P, 'put'>>> {
    return firstValueFrom(this.request('put', path, args[0]));
  }

  patch<P extends PathsWith<'patch'>>(
    path: P,
    ...args: Args<Operation<P, 'patch'>>
  ): Promise<Result<Operation<P, 'patch'>>> {
    return firstValueFrom(this.request('patch', path, args[0]));
  }

  delete<P extends PathsWith<'delete'>>(
    path: P,
    ...args: Args<Operation<P, 'delete'>>
  ): Promise<Result<Operation<P, 'delete'>>> {
    return firstValueFrom(this.request('delete', path, args[0]));
  }

  uploadProductImage(id: number, file: File): Promise<Schema['ProductUpdateImageResponse']> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(
      this.send<Schema['ProductUpdateImageResponse']>('patch', `/api/Product/${id}/image`, form),
    );
  }

  private request<T>(
    method: Method,
    path: string,
    options?: { path?: object; query?: object; body?: unknown },
  ): Observable<T> {
    return this.send<T>(method, buildUrl(path, options?.path), options?.body, options?.query);
  }

  private send<T>(method: Method, url: string, body?: unknown, query?: object): Observable<T> {
    // Sem a barra do começo, o endereço vale a partir do <base href>: /pdv/api ou /gerencial/api.
    const limit =
      body instanceof FormData
        ? this.timeouts.upload
        : this.timeouts[method === 'get' ? 'read' : 'write'];

    return this.http
      .request<T>(method, url.replace(/^\//, ''), { body, params: cleanQuery(query) })
      .pipe(
        // Desistir cancela o pedido no navegador, mas o servidor ainda pode terminar de gravar.
        timeout({ first: limit }),
        catchError((e: HttpErrorResponse | TimeoutError) =>
          throwError(() =>
            e instanceof TimeoutError
              ? new ApiError(
                  0,
                  method === 'get'
                    ? 'O servidor demorou demais para responder. Tente de novo.'
                    : 'O servidor demorou demais para responder. Confira se foi gravado antes de repetir.',
                )
              : ApiError.from(e),
          ),
        ),
      );
  }
}

export function buildUrl(path: string, params: object = {}): string {
  const values = params as Record<string, unknown>;

  return path.replace(/\{(\w+)\}/g, (_, name: string) => {
    if (values[name] === undefined) throw new Error(`Faltou o parâmetro ${name} em ${path}`);
    return encodeURIComponent(String(values[name]));
  });
}

/** Filtros vazios não vão para a URL. */
export function cleanQuery(query: object = {}): Record<string, string> {
  return Object.fromEntries(
    Object.entries(query)
      .filter(([, v]) => v !== undefined && v !== null && v !== '')
      .map(([k, v]) => [k, String(v)]),
  );
}
