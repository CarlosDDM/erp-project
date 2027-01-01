import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { Department } from './departments';

/** Quadrado da cor e o nome do departamento. */
@Component({
  selector: 'app-department',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (department(); as d) {
    <i aria-hidden="true" [style.background]="d.color"></i>{{ d.name }}
  }`,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 8px;
    }
    i {
      flex: none;
      width: 10px;
      height: 10px;
      border-radius: 2px;
    }
  `,
})
export class DepartmentTag {
  readonly department = input<Department>();
}
