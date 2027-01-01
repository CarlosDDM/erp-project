import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Operator, Session } from '../../core/session';
import { UI } from '../../ui';

export interface StoreOption {
  id: number;
  name: string;
}
export interface OperatorOption {
  id: number;
  name: string;
  companyIds: number[];
}

/** Escolha de loja e operador. Provisória: será trocada pelo login. */
@Component({
  selector: 'app-operator-form',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="enter()">
    <ui-field label="Loja"
      ><select name="store" [(ngModel)]="companyId">
        @for (s of stores(); track s.id) {
          <option [ngValue]="s.id">{{ s.name }}</option>
        }
      </select></ui-field
    >
    <ui-field
      label="Operador"
      [hint]="
        inStore().length
          ? undefined
          : 'Nenhum operador nesta loja. Cadastre um login no Gerencial, em Configurações, Logins.'
      "
    >
      <select name="user" [(ngModel)]="userId">
        @for (u of inStore(); track u.id) {
          <option [ngValue]="u.id">{{ u.name }}</option>
        }
      </select></ui-field
    >
    <button uiButton [disabled]="!userId()">Entrar</button>
  </form>`,
})
export class OperatorForm {
  readonly stores = input.required<StoreOption[]>();
  readonly operators = input.required<OperatorOption[]>();
  readonly chosen = output<Operator>();
  private readonly session = inject(Session);

  protected readonly companyId = linkedSignal<number | null>(() => {
    const list = this.stores();
    return (list.find((s) => s.id === this.session.companyId()) ?? list[0])?.id ?? null;
  });
  protected readonly inStore = computed(() =>
    this.operators().filter((o) => o.companyIds.includes(this.companyId()!)),
  );
  protected readonly userId = linkedSignal<number | null>(() => {
    const list = this.inStore();
    return (list.find((u) => u.id === this.session.userId()) ?? list[0])?.id ?? null;
  });

  protected enter(): void {
    const store = this.stores().find((s) => s.id === this.companyId())!;
    const user = this.inStore().find((u) => u.id === this.userId())!;
    this.chosen.emit({
      companyId: store.id,
      companyName: store.name,
      userId: user.id,
      userName: user.name,
    });
  }
}
