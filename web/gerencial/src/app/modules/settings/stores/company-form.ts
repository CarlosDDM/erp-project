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
import type { Schema } from '../../../core/api/api';
import { createTask } from '@erp/comum/core/task';
import { Lookups } from '../../../shared/stores/lookups';
import { UI } from '@erp/comum/ui';
import { CompaniesService } from './companies.service';

@Component({
  selector: 'app-company-form',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<form class="stack" (ngSubmit)="save()">
    <ui-field label="Nome"><input name="name" maxlength="100" [(ngModel)]="name" /></ui-field
    ><ui-field label="Tipo"
      ><select name="type" [(ngModel)]="type">
        <option value="Matriz">Matriz</option>
        <option value="Filial">Filial</option>
      </select></ui-field
    >
    @if (type() === 'Filial') {
      <ui-field label="Matriz"
        ><select name="parent" [(ngModel)]="parent">
          @for (m of heads(); track m.id) {
            <option [ngValue]="m.id">{{ m.name }}</option>
          }
        </select></ui-field
      >
    }
    <ui-field label="CNPJ"><input name="cnpj" maxlength="18" [(ngModel)]="cnpj" /></ui-field
    ><button uiButton [busy]="task.busy()" [disabled]="!valid()">Salvar loja</button>
  </form>`,
})
export class CompanyForm {
  readonly company = input<Schema['CompanyResponse'] | null>(null);
  readonly saved = output<void>();
  private readonly companiesService = inject(CompaniesService);
  private readonly active = inject(Lookups).companies();
  protected readonly task = createTask();
  protected readonly heads = computed(() =>
    (this.active.data() ?? []).filter((c) => c.type === 'Matriz' && c.id !== this.company()?.id),
  );
  protected readonly name = linkedSignal(() => this.company()?.name ?? '');
  protected readonly type = linkedSignal<Schema['CompanyType']>(
    () => this.company()?.type ?? 'Filial',
  );
  protected readonly parent = linkedSignal<number | null>(
    () => this.company()?.parentCompanyId ?? this.heads()[0]?.id ?? null,
  );
  protected readonly cnpj = linkedSignal(() => this.company()?.cnpj ?? '');
  protected readonly valid = computed(
    () => this.name().trim() !== '' && (this.type() === 'Matriz' || this.parent() !== null),
  );

  protected async save(): Promise<void> {
    const body = {
      name: this.name().trim(),
      type: this.type(),
      cnpj: this.cnpj().trim() || null,
      parentCompanyId: this.type() === 'Filial' ? this.parent() : null,
    };
    const id = this.company()?.id;
    if (
      await this.task.run(
        () => (id ? this.companiesService.update(id, body) : this.companiesService.create(body)),
        'Loja salva.',
      )
    )
      this.saved.emit();
  }
}
