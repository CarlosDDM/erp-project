import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { FORMATS } from '../../core/format';
import { load } from '../../core/load';
import { UI } from '../../ui';
import { CashSessionsService } from '../sales/cash-sessions.service';

/** Quem está com o caixa aberto agora. */
@Component({
  selector: 'app-open-registers',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="sessions">
    @if (sessions.data()?.items; as list) {
      @if (list.length) {
        <ul>
          @for (s of list; track s.id) {
            <li>
              <span
                ><b>{{ s.userName }}</b
                ><small class="soft">{{ s.companyName }}</small></span
              ><span class="soft">desde {{ s.openedAt | when }}</span>
            </li>
          }
        </ul>
      } @else {
        <p class="soft">Nenhum caixa aberto agora.</p>
      }
    }
  </ui-load>`,
  styles:
    'ul { margin: 0; padding: 0; list-style: none; } li { flex-wrap: wrap; display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 0; border-bottom: 1px solid var(--line); } li:last-child { border: 0; } .soft { font-size: 14px; } li > :last-child { flex: none; text-align: right; } small { display: block; font-size: 14px; }',
})
export class OpenRegisters {
  readonly companyId = input<number | null>(null);
  private readonly cashSessionsService = inject(CashSessionsService);
  protected readonly sessions = load(
    () => ({ CompanyId: this.companyId() ?? undefined, Status: 'Open' as const, PageSize: 8 }),
    (query) => this.cashSessionsService.list(query),
  );
}
