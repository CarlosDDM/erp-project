import { Pipe, PipeTransform } from '@angular/core';

const money = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const quantity = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 3 });
const percent = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});
const dateTime = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' });
const EMPTY = '–';

export const formatMoney = (value: number): string => money.format(value).replace('\u00a0', ' ');

@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform = (value: number | null | undefined): string =>
    value == null ? EMPTY : formatMoney(value);
}

@Pipe({ name: 'qty' })
export class QuantityPipe implements PipeTransform {
  transform = (value: number | null | undefined): string =>
    value == null ? EMPTY : quantity.format(value);
}

@Pipe({ name: 'pct' })
export class PercentPipe implements PipeTransform {
  transform = (value: number | null | undefined): string =>
    value == null ? EMPTY : `${percent.format(value)}%`;
}

@Pipe({ name: 'when' })
export class DateTimePipe implements PipeTransform {
  transform = (value: string | null | undefined): string =>
    value ? dateTime.format(new Date(value)).replace(',', '') : EMPTY;
}

/** Nomes que a API usa nos enums, como aparecem para as pessoas. */
const labels: Record<string, string> = {
  Cash: 'Dinheiro',
  Pix: 'Pix',
  CreditCard: 'Cartão de crédito',
  DebitCard: 'Cartão de débito',
  Pending: 'Pendente',
  Approved: 'Paga',
  Canceled: 'Cancelada',
  Sent: 'Enviada',
  Received: 'Recebida',
  Open: 'Aberto',
  Closed: 'Fechado',
  Unit: 'Unidade',
  Kg: 'Quilo',
  Lt: 'Litro',
  Matriz: 'Matriz',
  Filial: 'Filial',
  Department: 'Departamento',
  Section: 'Seção',
  Category: 'Categoria',
  Product: 'Produto',
  Simulation: 'Simulação',
  Purchase: 'Compra',
  Sale: 'Venda',
  Devolution: 'Devolução',
  Adjustment: 'Ajuste',
  TransferIn: 'Transferência recebida',
  TransferOut: 'Transferência enviada',
  SaleCancellation: 'Venda cancelada',
  PurchaseReversal: 'Estorno de entrada',
  Draft: 'Rascunho',
  AwaitingCount: 'Aguardando conferência',
  Counted: 'Conferida',
  Divergent: 'Com divergência',
  Completed: 'Concluída',
  Reversed: 'Estornada',
  Supply: 'Suprimento',
  Withdrawal: 'Sangria',
  DevolutionRefund: 'Reembolso',
  Brand: 'Marca',
  Company: 'Loja',
  User: 'Operador',
  Day: 'Dia',
  Month: 'Mês',
  Revenue: 'Faturamento',
  Profit: 'Lucro',
  Quantity: 'Quantidade',
  SimplesNacional: 'Simples Nacional',
  SimplesNacionalExcessoSublimite: 'Simples Nacional, acima do sublimite',
  RegimeNormal: 'Regime normal',
  Mei: 'MEI',
};

export const labelOf = (value: string): string => labels[value] ?? value;

@Pipe({ name: 'label' })
export class LabelPipe implements PipeTransform {
  transform = (value: string | null | undefined): string => (value ? labelOf(value) : EMPTY);
}

export const FORMATS = [MoneyPipe, QuantityPipe, PercentPipe, DateTimePipe, LabelPipe] as const;
