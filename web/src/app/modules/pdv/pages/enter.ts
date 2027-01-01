import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { load } from '../../../core/load';
import { Operator, Session } from '../../../core/session';
import { EntryCard } from '../../../shared/entry/entry-card';
import { OperatorForm } from '../../../shared/entry/operator-form';
import { OtherAppLink } from '../../../shared/other-app-link';
import { UI } from '../../../ui';
import { EntryService } from '../services/entry.service';

/** A entrada própria do PDV: funciona com o Gerencial parado. */
@Component({
  selector: 'app-pdv-enter',
  imports: [UI, EntryCard, OperatorForm, OtherAppLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-entry-card>
    <ui-load [of]="options">
      @if (options.data(); as o) {
        @if (o.stores.length && o.operators.length) {
          <app-operator-form
            [stores]="o.stores"
            [operators]="o.operators"
            (chosen)="enter($event)"
          />
        } @else {
          <p>
            Ainda não há loja ou operador cadastrado.
            <a appOtherApp="gerencial">Cadastre no Gerencial</a> e volte aqui.
          </p>
        }
      }
    </ui-load>
  </app-entry-card>`,
})
export class PdvEnter {
  private readonly entryService = inject(EntryService);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  protected readonly options = load(
    () => true,
    () => this.entryService.options(),
  );

  protected enter(operator: Operator): void {
    this.session.enter(operator);
    void this.router.navigateByUrl('/');
  }
}
