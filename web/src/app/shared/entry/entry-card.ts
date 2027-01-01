import { ChangeDetectionStrategy, Component } from '@angular/core';

/** O quadro da entrada, igual no PDV e no Gerencial. */
@Component({
  selector: 'app-entry-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<main>
    <div class="card">
      <h1>Quem está operando?</h1>
      <p class="soft">Acesso de teste, sem senha. Não use em uma loja de verdade.</p>
      <ng-content />
    </div>
  </main>`,
  styles: `
    :host {
      display: contents;
    }
    main {
      display: grid;
      place-items: center;
      min-height: 100%;
      padding: 24px 16px;
      background: var(--bg);
    }
    .card {
      display: grid;
      gap: 12px;
      width: min(440px, 100%);
      padding: 28px;
      border: 1px solid var(--line);
      border-radius: 10px;
      background: var(--surface);
    }
  `,
})
export class EntryCard {}
