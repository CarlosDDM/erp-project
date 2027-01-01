import { blockSummary } from '../../shared/catalog/blocks';
import type { Product } from '../../shared/catalog/product-search';

/** Um selo só por linha, mesmo com venda e entrada bloqueadas. */
export function blockBadge(product: Product): string | null {
  const sale = blockSummary(product, 'Sale');
  const entry = blockSummary(product, 'StockEntry');
  return sale && entry ? 'Venda e entrada bloqueadas' : (sale ?? entry);
}
