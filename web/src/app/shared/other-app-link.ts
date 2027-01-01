import { Directive, inject, input } from '@angular/core';
import { APPS, OtherApp, isUp } from '../core/apps';
import { Confirm } from '../ui/confirm';

/**
 * Link para o outro serviço. Antes de sair confere se ele está no ar: parado, mostra um aviso aqui em vez
 * de uma página de erro do servidor.
 */
@Directive({
  selector: 'a[appOtherApp]',
  host: { '[attr.href]': 'apps[appOtherApp()].url', '(click)': 'go($event)' },
})
export class OtherAppLink {
  readonly appOtherApp = input.required<OtherApp>();
  protected readonly apps = APPS;
  private readonly confirm = inject(Confirm);

  protected async go(event: MouseEvent): Promise<void> {
    // Abrir em outra aba continua sendo com o navegador.
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
    event.preventDefault();
    await this.open();
  }

  private async open(): Promise<void> {
    const app = this.appOtherApp();
    const { name, url, stillWorks } = APPS[app];
    if (await isUp(app)) return location.assign(url);

    const again = await this.confirm.ask({
      title: `O ${name} está fora do ar`,
      text: `${stillWorks} Tente de novo daqui a pouco.`,
      action: 'Tentar de novo',
    });
    if (again) await this.open();
  }
}
