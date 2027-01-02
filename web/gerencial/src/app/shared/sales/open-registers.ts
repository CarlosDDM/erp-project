import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { FORMATS } from '@erp/comum/core/format';
import { load } from '@erp/comum/core/load';
import { UI } from '@erp/comum/ui';
import { OpenRegistersService } from './open-registers.service';

/** Quem está com o caixa aberto agora. */
@Component({
  selector: 'app-open-registers',
  imports: [UI, FORMATS],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-load [of]="sessions">
    @if (sessions.data()?.items; as all) {
      @if (all.length) {
        <ul>
          @for (s of shown(); track s.id) {
            <li>
              <span
                ><b>{{ s.userName }}</b>
                @if (companyId() === null) {
                  <small class="soft">{{ s.companyName }}</small>
                }</span
              ><span class="soft">desde {{ s.openedAt | when }}</span>
            </li>
          }
        </ul>
        @if (all.length > shown().length) {
          <p class="soft">e mais {{ all.length - shown().length }}</p>
        }
      } @else {
        <p class="soft">Nenhum caixa aberto agora.</p>
      }
    }
  </ui-load>`,
  styles:
    'ul { margin: 0; padding: 0; list-style: none; } li { flex-wrap: wrap; display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 0; border-bottom: 1px solid var(--line); } li:first-child { padding-top: 0; } li:last-child { border: 0; } .soft { font-size: 14px; } li > :last-child { flex: none; text-align: right; } small { display: block; font-size: 14px; }',
})
export class OpenRegisters {
  readonly companyId = input<number | null>(null);
  /** Quantos nomes mostrar; os demais só são contados. */
  readonly limit = input(Number.MAX_SAFE_INTEGER);
  private readonly registers = inject(OpenRegistersService);
  protected readonly sessions = load(
    () => ({ id: this.companyId() }),
    ({ id }) => this.registers.list(id),
  );
  protected readonly shown = computed(() =>
    (this.sessions.data()?.items ?? []).slice(0, this.limit()),
  );
}
