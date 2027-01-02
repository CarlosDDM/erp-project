import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { load } from '@erp/comum/core/load';
import { Operator, Session } from '@erp/comum/core/session';
import { EntryCard } from '@erp/comum/entry/entry-card';
import { OperatorForm } from '@erp/comum/entry/operator-form';
import { UI } from '@erp/comum/ui';
import { EntryService } from '../services/entry.service';

/** A entrada própria da Conferência: funciona com o Gerencial parado. */
@Component({
  selector: 'app-counting-enter',
  imports: [UI, EntryCard, OperatorForm],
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
            Ainda não há loja ou operador cadastrado. Cadastre no Gerencial e atualize esta tela.
          </p>
        }
      }
    </ui-load>
  </app-entry-card>`,
})
export class CountingEnter {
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
