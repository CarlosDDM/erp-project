/** Como a nota é chamada nos títulos e avisos. */
export const receiptTitle = (number: string): string =>
  number ? `Nota ${number}` : 'Entrada sem número';

/** "hoje às 13:40" ou "em 30/12 às 09:15". */
export function moment(instant: string, now = new Date()): string {
  const date = new Date(instant);
  const time = date.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  return date.toDateString() === now.toDateString()
    ? `hoje às ${time}`
    : `em ${date.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })} às ${time}`;
}

/** Data sem hora, como vem da API (AAAA-MM-DD). */
export const day = (value: string | null): string =>
  value ? value.split('-').reverse().join('/') : '–';
