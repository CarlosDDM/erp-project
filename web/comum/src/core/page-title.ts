import { Injectable, signal } from '@angular/core';

/** Título da tela aberta, para a barra do celular. Quem escreve é o cabeçalho da página. */
@Injectable({ providedIn: 'root' })
export class PageTitle {
  readonly text = signal('');
}
