import { Injectable } from '@angular/core';
import { ApiClient, BodyFor, Method, PathsWith, QueryFor } from '@erp/comum/core/api';
import type { ProductContract } from '@erp/comum/catalog/contract';
import type { Conforms, Missing } from '@erp/comum/core/contract';
import type { SalesContract } from '@erp/comum/sales/contract';
import type { components, paths } from './schema';

export * from '@erp/comum/core/api';

/** Tipos do contrato da API: `Schema['OrderResponse']`. */
export type Schema = components['schemas'];

/** Envio e filtros de uma operação, para os serviços declararem seus parâmetros. */
export type BodyOf<M extends Method, P extends PathsWith<paths, M>> = BodyFor<paths, M, P>;
export type QueryOf<P extends PathsWith<paths, 'get'>> = QueryFor<paths, P>;

// A compilação quebra se a API deixar de atender o que as telas do comum leem e enviam.
export type Checked = Conforms<Missing<paths, ProductContract> | Missing<paths, SalesContract>>;

/** O cliente do schema desta API. */
@Injectable({ providedIn: 'root' })
export class Api extends ApiClient<paths> {}
