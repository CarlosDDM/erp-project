import type { Schema } from '../../core/api/api';

export type BlockType = Schema['ProductBlockType'];
type Block = Schema['ProductBlockResponse'];
type Product = Pick<Schema['ProductResponse'], 'name' | 'blocks'>;

/** Bloqueio que vale na loja: o dela ou, sem ele, o de todas. Não passa da matriz para a filial. */
export function blockFor(
  product: Product,
  type: BlockType,
  companyId: number | null | undefined,
): Block | undefined {
  const ofType = product.blocks.filter((b) => b.type === type);
  return ofType.find((b) => b.companyId === companyId) ?? ofType.find((b) => b.companyId === null);
}

/** Selo da lista: "Venda bloqueada" ou "Entrada bloqueada em 2 lojas". */
export function blockSummary(product: Product, type: BlockType): string | null {
  const ofType = product.blocks.filter((b) => b.type === type);
  if (!ofType.length) return null;

  const text = type === 'Sale' ? 'Venda bloqueada' : 'Entrada bloqueada';
  if (ofType.some((b) => b.companyId === null)) return text;
  return `${text} em ${ofType.length} ${ofType.length === 1 ? 'loja' : 'lojas'}`;
}

/** A mesma frase que a API responde quando recusa. */
export function blockMessage(product: Product, block: Block, place = 'nesta loja'): string {
  const what =
    block.type === 'Sale'
      ? `A venda de '${product.name}'`
      : `A entrada de '${product.name}' no estoque`;
  const reason = block.reason ? ` Motivo: ${block.reason.replace(/\.+$/, '')}.` : '';
  return `${what} está bloqueada ${place}.${reason}`;
}
