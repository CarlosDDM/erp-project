import { Injectable, Injector, inject, runInInjectionContext } from '@angular/core';
import { map } from 'rxjs';
import { Api, Schema } from '../../core/api/api';
import { Loader, load } from '../../core/load';

/** Listas pequenas usadas em filtros e formulários, buscadas uma vez. Chame ao criar o componente. */
@Injectable({ providedIn: 'root' })
export class Lookups {
  private readonly api = inject(Api);
  private readonly injector = inject(Injector);
  private readonly cache = new Map<string, Loader<unknown>>();

  companies(): Loader<Schema['CompanyResponse'][]> {
    return this.once('companies', () =>
      load(
        () => true,
        () => this.api.get('/api/Company', { query: { PageSize: 100 } }).pipe(map((p) => p.items)),
      ),
    );
  }

  suppliers(): Loader<Schema['SupplierResponse'][]> {
    return this.once('suppliers', () =>
      load(
        () => true,
        () => this.api.get('/api/Supplier', { query: { PageSize: 100 } }).pipe(map((p) => p.items)),
      ),
    );
  }

  users(): Loader<Schema['UserResponse'][]> {
    return this.once('users', () =>
      load(
        () => true,
        () => this.api.get('/api/User', { query: { PageSize: 100 } }).pipe(map((p) => p.items)),
      ),
    );
  }

  roles(): Loader<Schema['RoleResponse'][]> {
    return this.once('roles', () =>
      load(
        () => true,
        () => this.api.get('/api/Role'),
      ),
    );
  }

  categories(): Loader<Schema['CategoryTreeResponse'][]> {
    return this.once('categories', () =>
      load(
        () => true,
        () => this.api.get('/api/Category'),
      ),
    );
  }

  /** Depois de gravar um cadastro que aparece em outras telas. */
  refresh(name: 'companies' | 'suppliers' | 'users' | 'roles' | 'categories'): void {
    this.cache.get(name)?.reload();
  }

  private once<T>(name: string, create: () => Loader<T>): Loader<T> {
    let loader = this.cache.get(name) as Loader<T> | undefined;

    if (!loader) {
      loader = runInInjectionContext(this.injector, create);
      this.cache.set(name, loader);
    } else if (loader.error()) {
      loader.reload();
    }

    return loader;
  }
}
