import {
  ChangeDetectionStrategy,
  Component,
  EnvironmentInjector,
  inject,
  input,
  runInInjectionContext,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { from, switchMap } from 'rxjs';
import { load } from '../core/load';
import type { AppModule } from '../core/modules';
import { Icon } from '../ui/icon';

/** Um módulo na tela inicial. O aviso vem do próprio módulo; se falhar, o bloco continua abrindo. */
@Component({
  selector: 'app-module-tile',
  imports: [RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<a
    [routerLink]="'/' + module().path"
    [attr.aria-labelledby]="'nome-' + module().id"
    [attr.aria-describedby]="'texto-' + module().id + ' aviso-' + module().id"
    ><span class="head"
      ><span class="mark"><ui-icon [name]="module().icon" /></span
      ><strong [id]="'nome-' + module().id">{{ module().name }}</strong></span
    ><span class="what" [id]="'texto-' + module().id">{{ module().description }}</span
    ><span [id]="'aviso-' + module().id" [class]="'status ' + (status.data()?.tone ?? '')">
      @if (status.data(); as s) {
        @if (s.count) {
          <b>{{ s.count }}</b>
        }
        <span>{{ s.label }}</span>
      }
    </span></a
  >`,
  styles: `
    :host {
      display: grid;
    }
    a {
      display: grid;
      grid-template-columns: auto minmax(0, 1fr);
      grid-template-rows: auto auto 1fr;
      column-gap: 12px;
      padding: 14px 16px;
      border: 1px solid var(--line);
      border-radius: 10px;
      background: var(--surface);
      color: var(--ink);
    }
    a:hover {
      border-color: var(--action);
      color: var(--ink);
    }
    .head {
      display: contents;
    }
    .mark {
      grid-row: span 3;
      display: grid;
      place-items: center;
      width: 40px;
      height: 40px;
      border-radius: 8px;
      background: var(--tint);
      color: var(--action);
      font-size: 17px;
    }
    strong {
      font-size: 18px;
      font-weight: 600;
    }
    .what {
      color: var(--soft);
      font-size: 14px;
    }
    .status {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      align-self: end;
      gap: 6px;
      font-weight: 500;
    }
    .status:not(:empty) {
      margin-top: 8px;
    }
    b {
      font-size: 20px;
      font-weight: 600;
    }
    .bad {
      color: var(--red);
    }
    .good {
      color: var(--green);
    }
  `,
})
export class ModuleTile {
  readonly module = input.required<AppModule>();
  private readonly injector = inject(EnvironmentInjector);
  protected readonly status = load(
    () => (this.module().status ? this.module() : undefined),
    (module) =>
      from(module.status!()).pipe(
        switchMap((file) => runInInjectionContext(this.injector, file.default)),
      ),
  );
}
