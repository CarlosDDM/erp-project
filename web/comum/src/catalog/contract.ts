import type { Endpoint, Page } from '../core/contract';
import type { Packaging } from './packaging';

export type BlockType = 'Sale' | 'StockEntry';

export interface ProductBlock {
  type: BlockType;
  companyId: null | number;
  reason: null | string;
}

/** O que as telas compartilhadas leem de um produto: a resposta do PDV é enxuta e traz só isto. */
export interface Product {
  id: number;
  name: string;
  brand: null | string;
  barcode: null | string;
  type: 'Unit' | 'Kg' | 'Lt';
  imageUrl: null | string;
  blocks: ProductBlock[];
  categoryId?: null | number;
  currentPrice?: { price: number } | null;
  saleMultiple?: number | null;
  packagings?: Packaging[] | null;
  scannedPackagingId?: number | null;
}

/** A busca de produto. */
export interface ProductContract {
  '/api/Product': {
    get: Endpoint<Page<Product>, never, { Search?: string; CompanyId?: number; PageSize?: number }>;
  };
  '/api/Product/barcode/{barcode}': {
    get: Endpoint<Product, never, { companyId?: number }, { barcode: string }>;
  };
}
