import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { Tabs } from '@erp/comum/ui/tabs';
import { OldPurchases } from './old-purchases';
import { PurchasesService } from './purchases.service';
import { day, receiptTitle } from './receipt-title';
import { ReceiptsService } from './receipts.service';
import { SupplierSearch } from '../suppliers/supplier-search';

type Status = Schema['GoodsReceiptStatus'];

const STATUSES: { value: Status; label: string }[] = [
  { value: 'Draft', label: 'Rascunho' },
  { value: 'AwaitingCount', label: 'Aguardando conferência' },
  { value: 'Counted', label: 'Conferida' },
  { value: 'Divergent', label: 'Com divergência' },
  { value: 'Completed', label: 'Concluída' },
  { value: 'Canceled', label: 'Cancelada' },
  { value: 'Reversed', label: 'Estornada' },
];

@Component({
  selector: 'app-receipts',
  imports: [
    UI,
    FORMATS,
    FormsModule,
    RouterLink,
    Tabs,
    CompanySelect,
    SupplierSearch,
    OldPurchases,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Entradas" text="Notas de mercadoria recebida."
      ><a uiButton routerLink="/estoque/entradas/nova">Nova entrada</a></ui-page-header
    >
    @if (hasOld()) {
      <ui-tabs [tabs]="tabs" [(active)]="tab" />
    }
    @if (tab() === 'old') {
      <app-old-purchases />
    } @else {
      <ui-filters>
        <ui-field label="Situação"
          ><select [ngModel]="status()" (ngModelChange)="status.set($event)">
            <option [ngValue]="null">Todas as situações</option>
            @for (s of statuses; track s.value) {
              <option [ngValue]="s.value">{{ s.label }}</option>
            }
          </select></ui-field
        >
        <ui-field label="Loja"
          ><app-company-select empty="Todas as lojas" [(value)]="company"
        /></ui-field>
        <ui-field label="Fornecedor"
          ><app-supplier-search placeholder="Todos os fornecedores" [(value)]="supplier"
        /></ui-field>
      </ui-filters>
      <ui-load [of]="receipts">
        @if (receipts.data(); as list) {
          @if (list.items.length) {
            <div class="box">
              <table class="list">
                <thead>
                  <tr>
                    <th>Nota</th>
                    <th>Fornecedor</th>
                    <th>Loja</th>
                    <th>Chegada</th>
                    <th class="num">Itens</th>
                    <th class="num">Total</th>
                    <th>Situação</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of list.items; track r.id) {
                    <tr uiRow>
                      <th class="m-title">
                        <a data-open [routerLink]="['/estoque/entradas', r.id]">{{
                          title(r.number)
                        }}</a>
                      </th>
                      <td class="m-sub">{{ r.supplierName }}</td>
                      <td class="c-extra" data-label="Loja">{{ r.companyName }}</td>
                      <td data-label="Chegada">{{ day(r.arrivedOn) }}</td>
                      <td class="num c-extra" data-label="Itens">{{ r.itemCount }}</td>
                      <td class="num m-value">{{ r.total | money }}</td>
                      <td class="m-tag"><ui-badge [value]="r.status" /></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhuma nota com estes filtros." />
          }
        }
      </ui-load>
    }`,
})
export class Receipts {
  private readonly receiptsService = inject(ReceiptsService);
  private readonly purchasesService = inject(PurchasesService);
  protected readonly size = 20;
  protected readonly statuses = STATUSES;
  protected readonly title = receiptTitle;
  protected readonly day = day;
  protected readonly tabs = [
    { id: 'notes', label: 'Notas' },
    { id: 'old', label: 'Compras sem nota' },
  ];
  protected readonly tab = signal('notes');
  protected readonly status = signal<Status | null>(null);
  protected readonly company = signal<number | null>(null);
  protected readonly supplier = signal<number | null>(null);
  protected readonly page = linkedSignal(() => {
    this.status();
    this.company();
    this.supplier();
    return 1;
  });
  protected readonly receipts = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      Status: this.status() ?? undefined,
      CompanyId: this.company() ?? undefined,
      SupplierId: this.supplier() ?? undefined,
    }),
    (query) => this.receiptsService.list(query),
  );
  /** A aba das compras antigas só aparece para quem as tem. */
  private readonly old = load(
    () => true,
    () => this.purchasesService.list({ PageSize: 1 }),
  );
  protected readonly hasOld = () => (this.old.data()?.totalCount ?? 0) > 0;
}
