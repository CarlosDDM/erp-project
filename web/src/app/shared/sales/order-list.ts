import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Schema } from '../../core/api/api';
import { lastDays, toInstants } from '../../core/dates';
import { FORMATS, labelOf } from '../../core/format';
import { load } from '../../core/load';
import { openParam } from '../../core/open-param';
import { UI } from '../../ui';
import { PeriodFilter } from '../../ui/period';
import { CompanySelect } from '../stores/company-select';
import { OrderDetail } from './order-detail';
import { OrdersService } from './orders.service';
import { PAYMENT_METHODS, PaymentMethod } from './payment-methods';

type Order = Schema['OrderSummaryResponse'];

const hour = new Intl.DateTimeFormat('pt-BR', { timeStyle: 'short' });
const day = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
const short: Record<string, string> = {
  DebitCard: 'débito',
  CreditCard: 'crédito',
  Cash: 'dinheiro',
};

/** Vendas com filtros; ao abrir uma, mostra o detalhe e as ações. Usada no PDV e na administração. */
@Component({
  selector: 'app-order-list',
  imports: [UI, FORMATS, FormsModule, RouterLink, PeriodFilter, CompanySelect, OrderDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-filters>
      <ui-period [value]="period()" (valueChange)="period.set($event); page.set(1)" />
      <ui-field label="Situação"
        ><select [ngModel]="status()" (ngModelChange)="status.set($event); page.set(1)">
          <option [ngValue]="undefined">Situação</option>
          @for (s of statuses; track s) {
            <option [ngValue]="s">{{ s | label }}</option>
          }
        </select></ui-field
      >
      <ui-field label="Pagamento"
        ><select [ngModel]="method()" (ngModelChange)="method.set($event); page.set(1)">
          <option [ngValue]="undefined">Pagamento</option>
          @for (m of methods; track m) {
            <option [ngValue]="m">{{ m | label }}</option>
          }
        </select></ui-field
      >
      @if (!fixedCompany()) {
        <ui-field label="Loja"
          ><app-company-select
            empty="Todas as lojas"
            [value]="company()"
            (valueChange)="company.set($event); page.set(1)"
        /></ui-field>
      }
    </ui-filters>
    <ui-load [of]="orders">
      @if (orders.data(); as list) {
        @if (list.items.length) {
          <p class="summary">
            <span class="soft"
              >{{ list.totalCount }} {{ list.totalCount === 1 ? 'venda' : 'vendas' }}</span
            >
            @if (list.paidAmount !== undefined) {
              <span
                ><span class="sr-only">Total das pagas:</span>
                <b>{{ list.paidAmount | money }}</b></span
              >
            }
          </p>
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Venda</th>
                  <th>Data</th>
                  @if (!fixedCompany()) {
                    <th>Loja</th>
                  }
                  <th>Operador</th>
                  <th>Pagamento</th>
                  <th class="num">Total</th>
                  <th>Situação</th>
                </tr>
              </thead>
              <tbody>
                @for (o of list.items; track o.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <a
                        data-open
                        [routerLink]="[]"
                        [queryParams]="{ venda: o.id }"
                        queryParamsHandling="merge"
                        >Venda {{ o.id }}</a
                      >
                      @if (o.channelName) {
                        <small class="soft channel">{{ o.channelName }}</small>
                      }
                    </th>
                    <td class="m-hide">{{ o.paidAt ?? o.createdAt | when }}</td>
                    @if (!fixedCompany()) {
                      <td class="m-hide">{{ o.companyName }}</td>
                    }
                    <td class="m-hide">{{ o.userName }}</td>
                    <td class="m-hide">{{ payments(o) }}</td>
                    <td class="only-narrow m-sub">{{ summary(o) }}</td>
                    <td class="num strong m-value">{{ o.amount | money }}</td>
                    <td class="m-tag">
                      @if (o.status === 'Canceled') {
                        <ui-badge value="Canceled" />
                      } @else if (o.hasDevolution) {
                        <ui-badge text="Com devolução" />
                      } @else if (o.status === 'Pending') {
                        <ui-badge value="Pending" />
                      } @else {
                        <span class="soft">{{ o.status | label }}</span>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty text="Nenhuma venda neste período." />
        }
      }
    </ui-load>
    @if (opened.id(); as id) {
      <ui-dialog [title]="'Venda ' + id" [width]="760" (closed)="opened.close()"
        ><app-order-detail [id]="id" (changed)="orders.reload()"
      /></ui-dialog>
    }`,
  styles: `
    :host {
      display: block;
    }
    .summary {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      max-width: none;
      margin-bottom: 8px;
    }
    .channel {
      display: block;
      font-size: 13px;
      font-weight: 400;
    }
    .summary b {
      font-size: 18px;
      font-weight: 600;
    }
  `,
})
export class OrderList {
  readonly fixedCompany = input<number>();
  private readonly ordersService = inject(OrdersService);
  protected readonly size = 20;
  protected readonly statuses: Schema['OrderStatus'][] = ['Approved', 'Pending', 'Canceled'];
  protected readonly methods = PAYMENT_METHODS;
  protected readonly period = signal(lastDays(7));
  protected readonly status = signal<Schema['OrderStatus'] | undefined>(undefined);
  protected readonly method = signal<PaymentMethod | undefined>(undefined);
  protected readonly company = linkedSignal<number | null>(() => this.fixedCompany() ?? null);
  protected readonly page = signal(1);
  protected readonly opened = openParam('venda');
  protected readonly orders = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      CompanyId: this.company() ?? undefined,
      Status: this.status(),
      PaymentMethod: this.method(),
      ...toInstants(this.period()),
    }),
    (query) => this.ordersService.list(query),
  );
  private readonly oneDay = computed(() => this.period().from === this.period().to);

  protected payments(order: Order): string {
    return order.paymentMethods?.map(labelOf).join(', ') || '–';
  }

  /** Linha de resumo do celular: "14:12, dinheiro". */
  protected summary(order: Order): string {
    const date = new Date(order.paidAt ?? order.createdAt);
    const when = this.oneDay() ? hour.format(date) : `${day.format(date)} ${hour.format(date)}`;
    const how = order.paymentMethods?.map((m) => short[m] ?? labelOf(m)).join(', ');
    return how ? `${when}, ${how}` : when;
  }
}
