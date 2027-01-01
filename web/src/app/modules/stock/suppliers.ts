import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Schema } from '../../core/api/api';
import { SuppliersService } from './suppliers.service';
import { load } from '../../core/load';
import { createTask } from '../../core/task';
import { Lookups } from '../../shared/stores/lookups';
import { UI } from '../../ui';

type Supplier = Schema['SupplierResponse'];

@Component({
  selector: 'app-suppliers',
  imports: [UI, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header title="Fornecedores"
      ><button uiButton type="button" (click)="open(null)">Novo fornecedor</button></ui-page-header
    >
    <ui-panel
      ><ui-filters>
        <ui-field label="Buscar"
          ><input
            maxlength="100"
            placeholder="Nome ou CNPJ"
            [ngModel]="search()"
            (change)="search.set($any($event.target).value.trim())" /></ui-field
        ><label class="check"
          ><input type="checkbox" [(ngModel)]="disabled" /> Mostrar desabilitados</label
        >
      </ui-filters>
      <ui-load [of]="suppliers">
        @if (suppliers.data(); as list) {
          @if (list.items.length) {
            <div class="scroll">
              <table>
                <thead>
                  <tr>
                    <th>Nome</th>
                    <th>CNPJ</th>
                    <th>Telefone</th>
                    <th>E-mail</th>
                    <th><span class="soft">Ações</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of list.items; track s.id) {
                    <tr>
                      <td class="strong">
                        {{ s.name }}
                        @if (s.isDisabled) {
                          <ui-badge value="Desabilitado" />
                        }
                      </td>
                      <td>{{ s.cnpj }}</td>
                      <td>{{ s.phone }}</td>
                      <td>{{ s.email }}</td>
                      <td class="num">
                        <button
                          uiButton
                          kind="quiet"
                          type="button"
                          [attr.aria-label]="'Editar ' + s.name"
                          (click)="open(s)"
                        >
                          Editar</button
                        ><button
                          uiButton
                          kind="quiet"
                          type="button"
                          [attr.aria-label]="
                            (s.isDisabled ? 'Habilitar ' : 'Desabilitar ') + s.name
                          "
                          (click)="toggle(s)"
                        >
                          {{ s.isDisabled ? 'Habilitar' : 'Desabilitar' }}
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <ui-pagination [total]="list.totalCount" [size]="size" [(page)]="page" />
          } @else {
            <ui-empty text="Nenhum fornecedor encontrado." />
          }
        }</ui-load
    ></ui-panel>
    @if (editing()) {
      <ui-dialog
        [title]="current()?.name ?? 'Novo fornecedor'"
        [width]="480"
        (closed)="editing.set(false)"
        ><form class="stack" (ngSubmit)="save()">
          <ui-field label="Nome"><input name="name" maxlength="100" [(ngModel)]="name" /></ui-field
          ><ui-field label="CNPJ"><input name="cnpj" maxlength="18" [(ngModel)]="cnpj" /></ui-field>
          <ui-field label="Telefone"
            ><input name="phone" type="tel" maxlength="20" [(ngModel)]="phone" /></ui-field
          ><ui-field label="E-mail"
            ><input name="email" type="email" maxlength="100" [(ngModel)]="email" /></ui-field
          ><button uiButton [busy]="task.busy()" [disabled]="!complete()">Salvar fornecedor</button>
        </form></ui-dialog
      >
    }`,
})
export class Suppliers {
  private readonly suppliersService = inject(SuppliersService);
  private readonly lookups = inject(Lookups);
  protected readonly task = createTask();
  protected readonly size = 20;
  protected readonly search = signal('');
  protected readonly disabled = signal(false);
  protected readonly page = linkedSignal(() => {
    this.search();
    this.disabled();
    return 1;
  });
  protected readonly suppliers = load(
    () => ({
      Search: this.search(),
      IncludeDisabled: this.disabled(),
      Page: this.page(),
      PageSize: this.size,
    }),
    (query) => this.suppliersService.list(query),
  );
  protected readonly editing = signal(false);
  protected readonly current = signal<Supplier | null>(null);
  protected readonly name = signal('');
  protected readonly cnpj = signal('');
  protected readonly phone = signal('');
  protected readonly email = signal('');
  protected readonly complete = computed(() =>
    [this.name(), this.cnpj(), this.phone(), this.email()].every((v) => v.trim()),
  );

  protected open(s: Supplier | null): void {
    this.current.set(s);
    this.name.set(s?.name ?? '');
    this.cnpj.set(s?.cnpj ?? '');
    this.phone.set(s?.phone ?? '');
    this.email.set(s?.email ?? '');
    this.editing.set(true);
  }

  protected async save(): Promise<void> {
    const body = {
      name: this.name().trim(),
      cnpj: this.cnpj().trim(),
      phone: this.phone().trim(),
      email: this.email().trim(),
    };
    const id = this.current()?.id;
    if (
      await this.task.run(
        () => (id ? this.suppliersService.update(id, body) : this.suppliersService.create(body)),
        'Fornecedor salvo.',
      )
    ) {
      this.editing.set(false);
      this.refresh();
    }
  }

  protected async toggle(s: Supplier): Promise<void> {
    const path = { id: s.id };
    if (
      await this.task.run(
        () =>
          s.isDisabled
            ? this.suppliersService.enable(path.id)
            : this.suppliersService.disable(path.id),
        s.isDisabled ? 'Fornecedor habilitado.' : 'Fornecedor desabilitado.',
      )
    )
      this.refresh();
  }

  private refresh(): void {
    this.suppliers.reload();
    this.lookups.refresh('suppliers');
  }
}
