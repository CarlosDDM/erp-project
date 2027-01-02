/** Datas de filtro no formato do campo de data (AAAA-MM-DD), sempre no fuso do computador. */
export interface Period {
  from: string;
  to: string;
}

export const toInputDate = (date: Date): string =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

export const lastDays = (days: number): Period => {
  const now = new Date();
  return {
    from: toInputDate(new Date(now.getFullYear(), now.getMonth(), now.getDate() - days + 1)),
    to: toInputDate(now),
  };
};

/** Início e fim do período em UTC, com o último dia inteiro incluído. */
export const toInstants = (period: Period): { From?: string; To?: string } => ({
  From: period.from ? new Date(`${period.from}T00:00:00`).toISOString() : undefined,
  To: period.to ? new Date(`${period.to}T23:59:59.999`).toISOString() : undefined,
});
