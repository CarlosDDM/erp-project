import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Schema } from '../../core/api/api';
import { CashSessionsService } from './cash-sessions.service';
import { lastDays, toInstants } from '@erp/comum/core/dates';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { RouterLink } from '@angular/router';
import { openParam } from '@erp/comum/core/open-param';
import { ClosingTable, closingResult } from '@erp/comum/sales/closing-table';
import { CompanySelect } from '../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { PeriodFilter } from '@erp/comum/ui/period';

@Component({
  selector: 'app-registers',
  imports: [UI, FORMATS, FormsModule, RouterLink, PeriodFilter, CompanySelect, ClosingTable],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Caixas"
      text="Quem abriu, quem fechou e se os valores bateram."
    />
    <ui-filters>
      <ui-period [(value)]="period" /><ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company" /></ui-field
      ><ui-field label="Situação"
        ><select [(ngModel)]="status">
          <option [ngValue]="undefined">Situação</option>
          <option value="Open">Abertos</option>
          <option value="Closed">Fechados</option>
        </select></ui-field
      >
    </ui-filters>
    <ui-load [of]="sessions">
      @if (sessions.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Caixa</th>
                  <th>Operador</th>
                  <th>Loja</th>
                  <th>Aberto em</th>
                  <th>Fechado em</th>
                  <th class="num">Abertura</th>
                  <th class="num">Diferença</th>
                </tr>
              </thead>
              <tbody>
                @for (s of list.items; track s.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <a
                        data-open
                        [routerLink]="[]"
                        [queryParams]="{ caixa: s.id }"
                        queryParamsHandling="merge"
                        >Caixa {{ s.id }}</a
                      >
                    </th>
                    <td class="m-sub">{{ s.userName }}</td>
                    <td class="m-hide">{{ s.companyName }}</td>
                    <td data-label="Aberto em">{{ s.openedAt | when }}</td>
                    <td class="m-hide">{{ s.closedAt | when }}</td>
                    <td class="num" data-label="Abertura">
                      @if (s.openingKnown) {
                        {{ s.openingAmount | money }}
                      } @else {
                        <span class="soft">Não informada</span>
                      }
                    </td>
                    <td class="num m-tag">
                      @if (s.status === 'Open') {
                        <ui-badge value="Open" />
                      } @else {
                        <span
                          [class.bad]="(s.totalDifference ?? 0) < 0"
                          [class.soft]="!s.totalDifference"
                          >{{ result(s) }}</span
                        >
                      }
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
      }
    </ui-load>
    @if (opened.id(); as id) {
      <ui-dialog [title]="'Caixa ' + id" [width]="720" (closed)="opened.close()"
        ><ui-load [of]="detail">
          @if (detail.data(); as s) {
            <div class="stack">
              <p class="soft">
                {{ s.companyName }}, aberto por {{ s.userName }}
                {{
                  s.openingKnown
                    ? 'com ' + (s.openingAmount | money) + '.'
                    : 'sem informar o dinheiro da gaveta.'
                }}
                @if (s.closingNote) {
                  Observação: {{ s.closingNote }}.
                }
              </p>
              @if (s.status === 'Closed') {
                <p class="result" [class.bad]="(s.totalDifference ?? 0) < 0">
                  {{ result(s) }}
                </p>
                <app-closing-table [session]="s" />
              } @else {
                <p>O caixa ainda está aberto. A conferência aparece depois do fechamento.</p>
              }
              @if (s.movements.length) {
                <h3>Movimentos</h3>
                <div class="box">
                  <table class="list">
                    <thead>
                      <tr>
                        <th>Tipo</th>
                        <th>Data</th>
                        <th>Forma</th>
                        <th>Motivo</th>
                        <th class="num">Valor</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (m of s.movements; track m.id) {
                        <tr>
                          <th class="m-title">{{ m.type | label }}</th>
                          <td class="m-sub">{{ m.createdAt | when }}</td>
                          <td data-label="Forma">{{ m.paymentMethod | label }}</td>
                          <td data-label="Motivo">{{ m.reason ?? '–' }}</td>
                          <td class="num m-value">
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
  styles: '.result { font-size: 20px; font-weight: 600; }',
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
  protected readonly opened = openParam('caixa');
  protected readonly result = closingResult;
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
    () => this.opened.id() ?? undefined,
    (id) => this.cashSessionsService.find(id),
  );
}
