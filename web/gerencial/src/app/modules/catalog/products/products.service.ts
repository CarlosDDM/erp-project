import { Injectable, inject } from '@angular/core';
import { Api, BodyOf, QueryOf, Schema } from '../../../core/api/api';

/** Cadastro de produtos. */
@Injectable()
export class ProductsService {
  private readonly api = inject(Api);

  list(query: QueryOf<'/api/Product'>) {
    return this.api.get('/api/Product', { query });
  }

  find(id: number, query: QueryOf<'/api/Product/{id}'>) {
    return this.api.get('/api/Product/{id}', { path: { id }, query });
  }

  create(body: BodyOf<'post', '/api/Product'>) {
    return this.api.post('/api/Product', { body });
  }

  update(id: number, body: BodyOf<'put', '/api/Product/{id}'>) {
    return this.api.put('/api/Product/{id}', { path: { id }, body });
  }

  setCategory(id: number, body: BodyOf<'put', '/api/Product/{id}/category'>) {
    return this.api.put('/api/Product/{id}/category', { path: { id }, body });
  }

  setBlock(
    id: number,
    type: Schema['ProductBlockType'],
    body: BodyOf<'put', '/api/Product/{id}/blocks/{type}'>,
  ) {
    return this.api.put('/api/Product/{id}/blocks/{type}', { path: { id, type }, body });
  }

  remove(id: number) {
    return this.api.delete('/api/Product/{id}', { path: { id } });
  }

  /** Preço de um produto recém-cadastrado; depois disso ele muda na Gestão. */
  setFirstPrice(body: BodyOf<'post', '/api/SellingPrice'>) {
    return this.api.post('/api/SellingPrice', { body });
  }

  setSaleMultiple(productId: number, multiple: number | null) {
    return this.api.put('/api/Product/{productId}/sale-multiple', {
      path: { productId },
      body: { multiple },
    });
  }

  addPackaging(productId: number, body: BodyOf<'post', '/api/Product/{productId}/packagings'>) {
    return this.api.post('/api/Product/{productId}/packagings', { path: { productId }, body });
  }

  updatePackaging(
    productId: number,
    id: number,
    body: BodyOf<'put', '/api/Product/{productId}/packagings/{id}'>,
  ) {
    return this.api.put('/api/Product/{productId}/packagings/{id}', {
      path: { productId, id },
      body,
    });
  }

  setPackagingPrice(
    productId: number,
    id: number,
    body: BodyOf<'put', '/api/Product/{productId}/packagings/{id}/price'>,
  ) {
    return this.api.put('/api/Product/{productId}/packagings/{id}/price', {
      path: { productId, id },
      body,
    });
  }

  removePackaging(productId: number, id: number) {
    return this.api.delete('/api/Product/{productId}/packagings/{id}', {
      path: { productId, id },
    });
  }

  uploadImage(id: number, file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.api.upload<Schema['ProductUpdateImageResponse']>(
      'patch',
      `/api/Product/${id}/image`,
      form,
    );
  }
}
