import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { Schema } from '../core/api/api';
import { toInputDate } from '@erp/comum/core/dates';
import { load } from '@erp/comum/core/load';
import { Session } from '@erp/comum/core/session';
import { UI } from '@erp/comum/ui';
import { CountingService } from '../services/counting.service';
import { ReadQueue } from '../services/read-queue.store';

/** As notas da loja esperando contagem. */
@Component({
  selector: 'app-counting-notes',
  imports: [UI, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<header>
      <div>
        <strong>Conferência</strong>
        <span class="soft"
          >{{ session.operator()?.companyName }}, {{ session.operator()?.userName }}</span
        >
      </div>
      <button type="button" (click)="leave()">Trocar</button>
    </header>
    <main>
      <h1>Notas para conferir</h1>
      <ui-search placeholder="Número ou fornecedor" label="Buscar nota" [(value)]="term" />
      @if (queue.pending().length) {
        <p class="pending" role="status">
          {{ queue.pending().length }} leitura(s) ainda por enviar neste aparelho.
        </p>
      }
      <ui-load [of]="notes">
        @if (shown(); as list) {
          @if (list.length) {
            <ul>
              @for (n of list; track n.id) {
                <li>
                  <a [routerLink]="['/nota', n.id]">
                    <span>
                      <strong>{{ n.supplierName }}</strong>
                      <small class="soft"
                        >{{ n.number ? 'Nota ' + n.number : 'Sem número'
                        }}{{ arrival(n.arrivedOn) }}</small
                      >
                      @if (n.startedBy) {
                        <ui-badge tone="info" [text]="'Contagem começada por ' + n.startedBy" />
                      }
                      @if (n.recount) {
                        <ui-badge tone="info" text="Contar de novo" />
                      }
                    </span>
                    <b aria-hidden="true">›</b>
                  </a>
                </li>
              }
            </ul>
          } @else {
            <ui-empty
              [text]="
                term() ? 'Nenhuma nota com essa busca.' : 'Nenhuma nota esperando conferência.'
              "
            />
          }
        }
      </ui-load>
    </main>`,
  styles: `
    :host {
      display: block;
      min-height: 100%;
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 60px;
      padding: 8px 16px;
      border-bottom: 1px solid var(--line);
    }
    header div {
      display: grid;
    }
    header button {
      min-height: 44px;
      min-width: 44px;
      border: 0;
      background: none;
      color: var(--action);
      font: 500 15px var(--sans);
      cursor: pointer;
    }
    main {
      display: grid;
      gap: 12px;
      width: min(640px, 100%);
      margin: 0 auto;
      padding: 20px 16px;
    }
    ui-search {
      max-width: none;
      height: 50px;
    }
    ul {
      margin: 0 -16px;
      padding: 0;
      list-style: none;
    }
    li {
      border-top: 1px solid var(--line);
    }
    li:last-child {
      border-bottom: 1px solid var(--line);
    }
    a {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-height: 72px;
      padding: 14px 16px;
      color: var(--ink);
    }
    a span {
      display: grid;
      justify-items: start;
      gap: 2px;
    }
    a strong {
      font-size: 17px;
    }
    b {
      font-size: 26px;
      font-weight: 400;
    }
    .pending {
      color: var(--red);
    }
  `,
})
export class Notes {
  private readonly countingService = inject(CountingService);
  private readonly router = inject(Router);
  protected readonly session = inject(Session);
  protected readonly queue = inject(ReadQueue);
  protected readonly term = signal('');
  protected readonly notes = load(
    () => this.session.companyId(),
    (companyId) => this.countingService.notes(companyId),
  );
  protected readonly shown = computed(() => {
    const term = this.term().toLocaleLowerCase('pt-BR');
    return this.notes
      .data()
      ?.filter(
        (n) => n.number.includes(term) || n.supplierName.toLocaleLowerCase('pt-BR').includes(term),
      );
  });

  constructor() {
    // Nota mandada conferir aparece sozinha.
    const timer = setInterval(() => this.notes.reload(), 20_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected arrival(date: Schema['CountingNoteResponse']['arrivedOn']): string {
    if (!date) return '';
    const day = new Date();
    if (date === toInputDate(day)) return ', chegou hoje';
    day.setDate(day.getDate() - 1);
    if (date === toInputDate(day)) return ', chegou ontem';
    return `, chegou em ${date.slice(8, 10)}/${date.slice(5, 7)}`;
  }

  protected leave(): void {
    this.session.leave();
    void this.router.navigateByUrl('/entrar');
  }
}
