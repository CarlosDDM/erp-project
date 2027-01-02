/** Separa "3*7891234567890" em quantidade e termo. */
export function parseEntry(text: string): { quantity: number | null; term: string } {
  const match = /^\s*(\d+(?:[.,]\d{1,3})?)\s*\*\s*(.*)$/.exec(text);
  return match
    ? { quantity: Number(match[1].replace(',', '.')), term: match[2].trim() }
    : { quantity: null, term: text.trim() };
}
