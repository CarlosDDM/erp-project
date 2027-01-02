import { ChangeDetectionStrategy, Component, inject, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Lookups } from '../../../shared/stores/lookups';

@Component({
  selector: 'app-role-select',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<select [attr.aria-label]="label()" [(ngModel)]="value">
    @for (r of roles.data(); track r.id) {
      <option [ngValue]="r.id">{{ r.type }}</option>
    }
  </select>`,
  styles: ':host { display: block; }',
})
export class RoleSelect {
  readonly value = model<number | null>(null);
  readonly label = input<string>();
  protected readonly roles = inject(Lookups).roles();
}
