/** Grava em grupos, para centenas de cadastros não levarem o tempo de uma fila. */
export async function many(count: number, create: (n: string) => Promise<unknown>): Promise<void> {
  const numbers = Array.from({ length: count }, (_, i) => String(i + 1).padStart(3, '0'));
  while (numbers.length) await Promise.all(numbers.splice(0, 8).map(create));
}
