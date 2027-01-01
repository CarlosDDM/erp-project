/**
 * Embalagens (caixa, fardo) e a conversão delas. O estoque e os relatórios são sempre em unidades; a venda
 * guarda quantas unidades cada embalagem tinha.
 */
export interface Packaging {
  id: number;
  name: string;
  units: number;
  price?: number | null;
  /** O PDV só recebe as ativas e não manda o campo. */
  isActive?: boolean;
}

interface Packaged {
  packagings?: Packaging[] | null;
  /** Preenchido quando o código lido é de uma embalagem. */
  scannedPackagingId?: number | null;
}

export const activePackagings = (product: Packaged): Packaging[] =>
  (product.packagings ?? []).filter((p) => p.isActive !== false);

export const scannedPackaging = (product: Packaged): Packaging | null =>
  activePackagings(product).find((p) => p.id === product.scannedPackagingId) ?? null;

/** Quantas embalagens (ou unidades, na venda avulsa) há numa linha de venda. */
export const packagesOf = (line: { quantity: number; packageUnits: number }): number =>
  Number((line.quantity / line.packageUnits).toFixed(3));

/** Nome da linha: o do produto e, numa embalagem, o dela. */
export const lineName = (line: { productName: string; packagingName: string | null }): string =>
  line.packagingName ? `${line.productName}, ${line.packagingName}` : line.productName;

/**
 * Entrada, ajuste e transferência contam unidades: uma caixa lida vira as unidades dela, com um aviso do que
 * foi lido. Sem embalagem lida, devolve a quantidade digitada.
 */
export function inUnits(
  product: Packaged,
  quantity: number | null,
): { quantity: number | null; note: string | null } {
  const packaging = scannedPackaging(product);
  if (!packaging) return { quantity, note: null };
  return {
    quantity: (quantity ?? 1) * packaging.units,
    note: `Lido: ${packaging.name}, com ${packaging.units} unidades. Informe em unidades.`,
  };
}
