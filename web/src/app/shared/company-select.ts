import { ChangeDetectionStrategy, Component, inject, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Lookups } from './lookups';

/** Sem `empty`, obriga a escolher uma loja. */
@Component({
  selector: 'app-company-select',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<select [attr.aria-label]="label()" [(ngModel)]="value">
    @if (empty()) {
      <option [ngValue]="null">{{ empty() }}</option>
    }
    @for (c of companies.data(); track c.id) {
      <option [ngValue]="c.id">{{ c.name }}</option>
    }
  </select>`,
  styles: ':host { display: block; }',
})
export class CompanySelect {
  readonly value = model<number | null>(null);
  readonly empty = input<string>();
  readonly label = input<string>();
  protected readonly companies = inject(Lookups).companies();
}
