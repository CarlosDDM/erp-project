import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable, TimeoutError, catchError, firstValueFrom, throwError, timeout } from 'rxjs';
export type Method = 'get' | 'post' | 'put' | 'patch' | 'delete';

// O formato dos caminhos é o do openapi-typescript. `Paths` é o schema da API de cada projeto, ou o
// contrato mínimo que o código comum declara para si (veja contract.ts).
type Operation<Paths, P extends keyof Paths, M extends Method> = M extends keyof Paths[P]
  ? Paths[P][M]
  : never;
export type PathsWith<Paths, M extends Method> = {
  [P in keyof Paths]: [Operation<Paths, P, M>] extends [never]
    ? never
    : [Operation<Paths, P, M>] extends [undefined]
      ? never
      : P;
}[keyof Paths] &
  string;

type Json<T> = T extends { content: { 'application/json': infer B } } ? B : never;
export type Result<O> = O extends { responses: infer R }
  ? R extends { 200: infer A }
    ? Json<A>
    : R extends { 201: infer A }
      ? Json<A>
      : void
  : never;
export type Body<O> = O extends { requestBody?: infer B } ? Json<NonNullable<B>> : never;
export type Query<O> = O extends { parameters: { query?: infer Q } } ? NonNullable<Q> : never;
type PathParams<O> = O extends { parameters: { path: infer P } } ? { path: P } : { path?: never };

export type Options<O> = PathParams<O> & { query?: Query<O>; body?: Body<O> };
type Args<O> = O extends { parameters: { path: object } }
  ? [options: Options<O>]
  : [options?: Options<O>];

/** O que de fato sai no pedido; os tipos por caminho conferem antes. */
type Sent = { path?: object; query?: object; body?: unknown } | undefined;

/** Envio e filtros de uma operação, para os serviços declararem seus parâmetros. */
export type BodyFor<Paths, M extends Method, P extends PathsWith<Paths, M>> = Body<
  Operation<Paths, P, M>
>;
export type QueryFor<Paths, P extends PathsWith<Paths, 'get'>> = Query<Operation<Paths, P, 'get'>>;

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

/**
 * Único acesso à API. Caminhos, filtros, envio e resposta são conferidos na compilação. Cada projeto o
 * estende com o schema da própria API, em core/api/api.ts.
 */
@Injectable({ providedIn: 'root' })
export class ApiClient<Paths> {
  private readonly http = inject(HttpClient);
  private readonly timeouts = inject(API_TIMEOUTS);

  get<P extends PathsWith<Paths, 'get'>>(
    path: P,
    ...args: Args<Operation<Paths, P, 'get'>>
  ): Observable<Result<Operation<Paths, P, 'get'>>> {
    return this.request('get', path, args[0] as Sent);
  }

  post<P extends PathsWith<Paths, 'post'>>(
    path: P,
    ...args: Args<Operation<Paths, P, 'post'>>
  ): Promise<Result<Operation<Paths, P, 'post'>>> {
    return firstValueFrom(this.request('post', path, args[0] as Sent));
  }

  put<P extends PathsWith<Paths, 'put'>>(
    path: P,
    ...args: Args<Operation<Paths, P, 'put'>>
  ): Promise<Result<Operation<Paths, P, 'put'>>> {
    return firstValueFrom(this.request('put', path, args[0] as Sent));
  }

  patch<P extends PathsWith<Paths, 'patch'>>(
    path: P,
    ...args: Args<Operation<Paths, P, 'patch'>>
  ): Promise<Result<Operation<Paths, P, 'patch'>>> {
    return firstValueFrom(this.request('patch', path, args[0] as Sent));
  }

  delete<P extends PathsWith<Paths, 'delete'>>(
    path: P,
    ...args: Args<Operation<Paths, P, 'delete'>>
  ): Promise<Result<Operation<Paths, P, 'delete'>>> {
    return firstValueFrom(this.request('delete', path, args[0] as Sent));
  }

  /** Envio de arquivo, que o schema não descreve. */
  upload<T>(method: 'post' | 'put' | 'patch', url: string, form: FormData): Promise<T> {
    return firstValueFrom(this.send<T>(method, url, form));
  }

  private request<T>(method: Method, path: string, options?: Sent): Observable<T> {
    return this.send<T>(method, buildUrl(path, options?.path), options?.body, options?.query);
  }

  private send<T>(method: Method, url: string, body?: unknown, query?: object): Observable<T> {
    // Sem a barra do começo, o endereço vale a partir do <base href> da tela.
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

/** O cliente visto pelos caminhos de um contrato; é a mesma classe para todos os projetos. */
export const injectApi = <Paths>(): ApiClient<Paths> => inject(ApiClient) as ApiClient<Paths>;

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
