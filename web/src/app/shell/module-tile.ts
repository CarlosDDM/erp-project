import { NgTemplateOutlet } from '@angular/common';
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
import { OtherAppLink } from '../shared/other-app-link';
import { Icon } from '../ui/icon';

/** Um módulo na tela inicial. O aviso vem do próprio módulo; se falhar, o bloco continua abrindo. */
@Component({
  selector: 'app-module-tile',
  imports: [NgTemplateOutlet, RouterLink, Icon, OtherAppLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ng-template #content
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
      </span></ng-template
    >
    @if (module().app; as app) {
      <a
        [appOtherApp]="app"
        [attr.aria-labelledby]="'nome-' + module().id"
        [attr.aria-describedby]="'texto-' + module().id + ' aviso-' + module().id"
        ><ng-container *ngTemplateOutlet="content"
      /></a>
    } @else {
      <a
        [routerLink]="'/' + module().path"
        [attr.aria-labelledby]="'nome-' + module().id"
        [attr.aria-describedby]="'texto-' + module().id + ' aviso-' + module().id"
        ><ng-container *ngTemplateOutlet="content"
      /></a>
    }`,
  styles: `
    :host {
      display: grid;
    }
    a {
      display: flex;
      flex-direction: column;
      min-height: 190px;
      padding: 22px;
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
      display: flex;
      align-items: center;
      gap: 12px;
    }
    .mark {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      border-radius: 8px;
      background: var(--tint);
      color: var(--action);
      font-size: 18px;
    }
    strong {
      font-size: 22px;
      font-weight: 600;
    }
    .what {
      margin-top: 12px;
      color: var(--soft);
    }
    .status {
      display: flex;
      align-items: baseline;
      gap: 8px;
      min-height: 35px;
      margin-top: auto;
      padding-top: 14px;
      font-weight: 500;
    }
    b {
      font-size: 24px;
      font-weight: 600;
    }
    .bad {
      color: var(--red);
    }
    .good {
      color: var(--green);
    }
    @media (max-width: 600px) {
      a {
        min-height: 0;
        padding: 16px;
      }
      .what {
        margin-top: 8px;
      }
      .status {
        min-height: 0;
        padding-top: 8px;
      }
      .status:empty {
        display: none;
      }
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
