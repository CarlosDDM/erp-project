import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { Schema } from '../../../core/api/api';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { openParam } from '@erp/comum/core/open-param';
import { Session } from '@erp/comum/core/session';
import { CompanySelect } from '../../../shared/stores/company-select';
import { UI } from '@erp/comum/ui';
import { ChannelsService } from '../channels/channels.service';
import { InboundDetail } from './inbound-detail';
import { InboundService } from './inbound.service';
import { STATUSES, badgeOf, numberOf } from '../labels';

@Component({
  selector: 'app-inbound-orders',
  imports: [UI, FORMATS, FormsModule, RouterLink, CompanySelect, InboundDetail],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Pedidos recebidos"
      text="O que chegou das lojas virtuais e dos vendedores, e o que precisa de você."
      ><button uiButton kind="secondary" type="button" (click)="orders.reload()">
        Atualizar
      </button></ui-page-header
    >
    <ui-filters>
      <ui-search
        label="Buscar pelo número"
        placeholder="Número do pedido"
        [value]="search()"
        (valueChange)="search.set($event)"
      />
      <ui-field label="Situação"
        ><select [ngModel]="status()" (ngModelChange)="status.set($event)">
          <option [ngValue]="undefined">Situação</option>
          @for (s of statuses; track s[0]) {
            <option [ngValue]="s[0]">{{ s[1].label }}</option>
          }
        </select></ui-field
      >
      <ui-field label="Canal"
        ><select [ngModel]="channel()" (ngModelChange)="channel.set($event)">
          <option [ngValue]="undefined">Todos os canais</option>
          @for (c of channels.data(); track c.id) {
            <option [ngValue]="c.id">{{ c.name }}</option>
          }
        </select></ui-field
      >
      <ui-field label="Loja"
        ><app-company-select empty="Todas as lojas" [(value)]="company"
      /></ui-field>
      <label class="check"
        ><input type="checkbox" [ngModel]="problems()" (ngModelChange)="problems.set($event)" /> Só
        com erro ou pendência</label
      >
    </ui-filters>
    <ui-load [of]="orders">
      @if (orders.data(); as list) {
        @if (list.items.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Pedido</th>
                  <th>Recebido</th>
                  <th>Canal</th>
                  <th class="c-extra">Loja</th>
                  <th class="num">Total</th>
                  <th>Situação</th>
                  <th>O que houve</th>
                </tr>
              </thead>
              <tbody>
                @for (o of list.items; track o.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <a
                        data-open
                        [routerLink]="[]"
                        [queryParams]="{ pedido: o.id }"
                        queryParamsHandling="merge"
                        >Pedido {{ number(o) }}</a
                      >
                    </th>
                    <td class="m-hide">{{ o.receivedAt | when }}</td>
                    <td class="m-sub">{{ o.channelName }}</td>
                    <td class="m-hide c-extra">{{ o.companyName }}</td>
                    <td class="num strong m-value">{{ o.total | money }}</td>
                    <td class="m-tag">
                      <ui-badge [text]="badge(o).label" [tone]="badge(o).tone" />
                    </td>
                    <td class="problem" data-open>{{ o.problem }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
        } @else {
          <ui-empty [text]="empty()">
            @if (channels.data()?.length === 0) {
              <a uiButton routerLink="/integracoes/canais">Criar o primeiro canal</a>
            }
          </ui-empty>
        }
      }
    </ui-load>
    @if (opened.id(); as id) {
      <ui-dialog title="Pedido recebido" [width]="820" (closed)="opened.close()"
        ><app-inbound-detail [id]="id" (changed)="orders.reload()"
      /></ui-dialog>
    }`,
  styles: `
    th a {
      white-space: nowrap;
    }
    .problem {
      max-width: 340px;
      font-size: 14px;
      color: var(--soft);
    }
    @media (max-width: 600px) {
      .problem {
        max-width: none;
        grid-column: 1 / -1;
      }
      .problem:empty {
        display: none !important;
      }
    }
  `,
})
export class InboundOrders {
  private readonly service = inject(InboundService);
  private readonly channelsService = inject(ChannelsService);
  protected readonly size = 20;
  protected readonly statuses = Object.entries(STATUSES) as [
    Schema['InboundOrderStatus'],
    { label: string },
  ][];
  protected readonly badge = badgeOf;
  protected readonly number = numberOf;
  protected readonly opened = openParam('pedido');

  protected readonly search = signal('');
  protected readonly status = signal<Schema['InboundOrderStatus'] | undefined>(undefined);
  protected readonly channel = signal<number | undefined>(undefined);
  protected readonly company = signal<number | null>(inject(Session).current.companyId);
  // Quem vem do aviso da tela de módulos ou do Resumo já chega com o filtro.
  protected readonly problems = signal(
    inject(ActivatedRoute).snapshot.queryParamMap.get('problemas') === '1',
  );
  protected readonly page = linkedSignal(() => {
    this.search();
    this.status();
    this.channel();
    this.company();
    this.problems();
    return 1;
  });
  protected readonly channels = load(
    () => true,
    () => this.channelsService.list(),
  );
  protected readonly orders = load(
    () => ({
      Page: this.page(),
      PageSize: this.size,
      CompanyId: this.company() ?? undefined,
      ChannelId: this.channel(),
      Status: this.status(),
      OnlyProblems: this.problems() || undefined,
      Search: this.search(),
    }),
    (query) => this.service.list(query),
  );

  constructor() {
    // Enquanto há pedido na fila, a lista se atualiza sozinha.
    let timer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      clearTimeout(timer);
      if (this.orders.data()?.items.some((o) => o.status === 'Received'))
        timer = setTimeout(() => this.orders.reload(), 2_000);
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(timer));
  }

  protected empty(): string {
    if (this.problems()) return 'Nenhum pedido com erro ou pendência.';
    return 'Nenhum pedido recebido com esse filtro.';
  }
}
