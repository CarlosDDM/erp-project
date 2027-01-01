import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Schema } from '../../core/api/api';
import { CashSessionsService } from './cash-sessions.service';
import { lastDays, toInstants } from '../../core/dates';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { ClosingTable } from '../../shared/sales/closing-table';
import { CompanySelect } from '../../shared/stores/company-select';
import { UI } from '../../ui';
import { PeriodFilter } from '../../ui/period';

@Component({
  selector: 'app-registers',
  imports: [UI, FORMATS, FormsModule, PeriodFilter, CompanySelect, ClosingTable],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Caixas"
      text="Quem abriu, quem fechou e se os valores bateram."
    />
    <ui-panel
      ><ui-filters>
        <ui-period [(value)]="period" /><ui-field label="Loja"
          ><app-company-select empty="Todas as lojas" [(value)]="company" /></ui-field
        ><ui-field label="Situação"
          ><select [(ngModel)]="status">
            <option [ngValue]="undefined">Todos</option>
            <option value="Open">Abertos</option>
            <option value="Closed">Fechados</option>
          </select></ui-field
        >
      </ui-filters>
      <ui-load [of]="sessions">
        @if (sessions.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Caixa</th>
                    <th>Loja</th>
                    <th>Operador</th>
                    <th>Aberto em</th>
                    <th>Fechado em</th>
                    <th class="num">Abertura</th>
                    <th>Situação</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of list.items; track s.id) {
                    <tr>
                      <td>{{ s.id }}</td>
                      <td>{{ s.companyName }}</td>
                      <td>{{ s.userName }}</td>
                      <td>{{ s.openedAt | when }}</td>
                      <td>{{ s.closedAt | when }}</td>
                      <td class="num">{{ s.openingAmount | money }}</td>
                      <td><ui-badge [value]="s.status" /></td>
                      <td class="num">
                        <button uiButton kind="quiet" type="button" (click)="opened.set(s.id)">
                          Ver caixa {{ s.id }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhum caixa neste período." />
          }
        }</ui-load
    ></ui-panel>
    @if (opened(); as id) {
      <ui-dialog [title]="'Caixa ' + id" [width]="720" (closed)="opened.set(null)"
        ><ui-load [of]="detail">
          @if (detail.data(); as s) {
            <div class="stack">
              <p class="soft">
                {{ s.companyName }}, aberto por {{ s.userName }} com {{ s.openingAmount | money }}.
                @if (s.closingNote) {
                  Observação: {{ s.closingNote }}.
                }
              </p>
              @if (s.status === 'Closed') {
                <app-closing-table [session]="s" />
              } @else {
                <p>O caixa ainda está aberto. A conferência aparece depois do fechamento.</p>
              }
              @if (s.movements.length) {
                <div class="scroll">
                  <h3>Movimentos</h3>
                  <table>
                    <thead>
                      <tr>
                        <th>Data</th>
                        <th>Tipo</th>
                        <th>Forma</th>
                        <th>Motivo</th>
                        <th class="num">Valor</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (m of s.movements; track m.id) {
                        <tr>
                          <td>{{ m.createdAt | when }}</td>
                          <td>{{ m.type | label }}</td>
                          <td>{{ m.paymentMethod | label }}</td>
                          <td>{{ m.reason ?? '–' }}</td>
                          <td class="num">
                            {{ m.type === 'Supply' ? '+' : '-' }} {{ m.amount | money }}
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </div>
          }
        </ui-load></ui-dialog
      >
    }`,
})
export class Registers {
  private readonly cashSessionsService = inject(CashSessionsService);
  protected readonly size = 20;
  protected readonly period = signal(lastDays(30));
  protected readonly company = signal<number | null>(null);
  protected readonly status = signal<Schema['CashSessionStatus'] | undefined>(undefined);
  protected readonly page = linkedSignal(() => {
    this.period();
    this.company();
    this.status();
    return 1;
  });
  protected readonly opened = signal<number | null>(null);
  protected readonly sessions = load(
    () => ({
      CompanyId: this.company() ?? undefined,
      Status: this.status(),
      Page: this.page(),
      PageSize: this.size,
      ...toInstants(this.period()),
    }),
    (query) => this.cashSessionsService.list(query),
  );
  protected readonly detail = load(
    () => this.opened() ?? undefined,
    (id) => this.cashSessionsService.find(id),
  );
}
