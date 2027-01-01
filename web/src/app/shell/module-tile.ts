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

/** Um módulo na prateleira. O número vem do próprio módulo; se falhar, a caixa continua abrindo. */
@Component({
  selector: 'app-module-tile',
  imports: [RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<a
    [routerLink]="'/' + module().path"
    [attr.aria-labelledby]="'nome-' + module().id"
    [attr.aria-describedby]="'dado-' + module().id"
    ><span class="box" [style.background]="module().color"
      ><span class="what"><ui-icon [name]="module().icon" />{{ module().description }}</span>
      <span class="status" [id]="'dado-' + module().id" [class.alert]="status.data()?.alert">
        @if (status.data(); as s) {
          <strong>{{ s.value }}</strong><span>{{ s.label }}</span>
        }
      </span></span
    ><span class="rail"
      ><b [id]="'nome-' + module().id">{{ module().name }}</b></span
    ></a
  >`,
  styles: `
    a {
      display: grid;
      align-items: end;
      color: inherit;
      text-decoration: none;
    }
    .box {
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      gap: 12px;
      height: 220px;
      margin: 0 24px;
      padding: 20px 22px 18px;
      border-radius: 6px 6px 0 0;
      transition: transform 0.14s;
    }
    .what {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      line-height: 1.3;
      font-weight: 500;
    }
    .what ui-icon {
      margin-top: -3px;
      font-size: 24px;
      color: var(--blue);
    }
    .status {
      display: grid;
      min-height: 84px;
      align-content: end;
    }
    strong {
      font: 700 clamp(46px, 5vw, 64px)/0.95 var(--display);
      color: var(--blue);
    }
    .status span {
      font-weight: 600;
    }
    .alert strong {
      color: var(--red);
    }
    a:hover .box,
    a:focus-visible .box {
      transform: translateY(-8px);
    }
    .rail {
      display: block;
      height: 54px;
      text-align: center;
      background: linear-gradient(var(--steel) 0 12px, transparent 12px);
    }
    b {
      display: inline-block;
      padding: 7px 24px 6px;
      background: var(--tag);
      font: 700 30px/1.1 var(--display);
    }
    @media (max-width: 820px) {
      .box {
        height: 196px;
        margin: 0 8px;
        padding: 14px;
      }
      .what {
        font-size: 15px;
      }
      .what ui-icon {
        display: none;
      }
      .status {
        min-height: 76px;
      }
      .status span {
        font-size: 15px;
        line-height: 1.25;
      }
      strong {
        font-size: 42px;
      }
      b {
        padding: 6px 14px 5px;
        font-size: 24px;
      }
    }
  `,
})
export class ModuleTile {
  readonly module = input.required<AppModule>();
  private readonly injector = inject(EnvironmentInjector);
  protected readonly status = load(
    () => this.module(),
    (module) =>
      from(module.status()).pipe(
        switchMap((file) => runInInjectionContext(this.injector, file.default)),
      ),
  );
}
