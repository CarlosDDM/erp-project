import type { Schema } from '../../../core/api/api';
import type { Period } from '@erp/comum/core/dates';

/** Filtros comuns às abas de relatórios. */
export interface ReportFilter {
  period: Period;
  companyId: number | null;
  categoryId: number | null;
}
export type SalesGroup = Schema['SalesGroupBy'];

export const SALES_GROUPS: SalesGroup[] = [
  'Product',
  'Category',
  'Section',
  'Department',
  'Brand',
  'Company',
  'User',
];

export const salesQuery = (filter: ReportFilter, groupBy: SalesGroup) => ({
  From: filter.period.from || undefined,
  To: filter.period.to || undefined,
  CompanyId: filter.companyId ?? undefined,
  CategoryId: filter.categoryId ?? undefined,
  groupBy,
});

/** Dias e meses chegam como 2026-12-31 e 2026-12. */
export const rowName = (value: string): string =>
  /^\d{4}-\d{2}(-\d{2})?$/.test(value) ? value.split('-').reverse().join('/') : value;
