import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Schema } from '../../../core/api/api';
import { load } from '@erp/comum/core/load';
import { openParam } from '@erp/comum/core/open-param';
import { createTask } from '@erp/comum/core/task';
import { UI } from '@erp/comum/ui';
import { Confirm } from '@erp/comum/ui/confirm';
import { ChannelForm } from './channel-form';
import { ChannelKey } from './channel-key';
import { ChannelsService } from './channels.service';
import { CHANNEL_TYPES } from '../labels';

type Channel = Schema['ChannelResponse'];

@Component({
  selector: 'app-channels',
  imports: [UI, FormsModule, ChannelForm, ChannelKey],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ui-page-header
      title="Canais"
      text="De onde vêm os pedidos: uma loja virtual ou um aplicativo de vendedores."
      ><button uiButton type="button" (click)="create()">Novo canal</button></ui-page-header
    >
    <ui-load [of]="channels">
      @if (channels.data(); as list) {
        @if (list.length) {
          <div class="box">
            <table class="list">
              <thead>
                <tr>
                  <th>Canal</th>
                  <th>Tipo</th>
                  <th>Loja</th>
                  <th>Chave</th>
                  <th>Situação</th>
                  <th><span class="sr-only">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                @for (c of list; track c.id) {
                  <tr uiRow>
                    <th class="m-title">
                      <button type="button" class="link" data-open (click)="edit(c)">
                        {{ c.name }}
                      </button>
                    </th>
                    <td class="m-sub">{{ types[c.type] }}</td>
                    <td data-label="Loja">{{ c.companyName }}</td>
                    <td class="soft" data-label="Chave">Termina em {{ c.apiKeyHint }}</td>
                    <td class="m-tag">
                      @if (c.isDisabled) {
                        <ui-badge text="Desligado" />
                      } @else if (c.secretUnreadable) {
                        <ui-badge text="Informe o segredo de novo" tone="bad" />
                      } @else {
                        <ui-badge text="Ligado" tone="good" />
                      }
                    </td>
                    <td class="num m-menu">
                      <ui-menu [label]="'Mais ações de ' + c.name">
                        <button role="menuitem" type="button" (click)="edit(c)">Editar</button>
                        <button role="menuitem" type="button" (click)="newKey(c)">
                          Trocar a chave
                        </button>
                        <button role="menuitem" type="button" (click)="toggle(c)">
                          {{ c.isDisabled ? 'Ligar' : 'Desligar' }}
                        </button>
                      </ui-menu>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        } @else {
          <ui-empty
            text="Nenhum canal cadastrado. Crie um para a loja virtual ou para os vendedores."
          />
        }
      }
    </ui-load>
    @if (editing(); as e) {
      <ui-dialog [title]="e.channel?.name ?? 'Novo canal'" [width]="620" (closed)="close()">
        <app-channel-form [channel]="e.channel" (saved)="saved($event)" />
      </ui-dialog>
    }
    @if (key(); as k) {
      <ui-dialog title="Chave do canal" [width]="560" (closed)="key.set(null)">
        <app-channel-key [apiKey]="k" (done)="key.set(null)" />
      </ui-dialog>
    }`,
})
export class Channels {
  private readonly service = inject(ChannelsService);
  private readonly confirm = inject(Confirm);
  protected readonly task = createTask();
  protected readonly types = CHANNEL_TYPES;
  /** O atalho de um erro (?canal=3) já abre o canal. */
  private readonly opened = openParam('canal');
  protected readonly channels = load(
    () => true,
    () => this.service.list(),
  );
  protected readonly editing = signal<{ channel: Channel | null } | null>(null);
  /** A chave recém-criada, mostrada uma única vez. */
  protected readonly key = signal<string | null>(null);

  constructor() {
    effect(() => {
      const id = this.opened.id();
      const channel = this.channels.data()?.find((c) => c.id === id);
      if (channel) untracked(() => this.editing.set({ channel }));
    });
  }

  protected create(): void {
    this.editing.set({ channel: null });
  }

  protected edit(channel: Channel): void {
    this.editing.set({ channel });
  }

  protected close(): void {
    this.editing.set(null);
    if (this.opened.id()) this.opened.close();
  }

  protected saved(key: string | null): void {
    this.close();
    this.key.set(key);
    this.channels.reload();
  }

  protected async newKey(channel: Channel): Promise<void> {
    const ok = await this.confirm.ask({
      title: `Trocar a chave de ${channel.name}?`,
      text: 'A chave atual para de funcionar na hora. O serviço que usa este canal precisa receber a nova.',
      action: 'Trocar a chave',
      danger: true,
    });
    if (!ok) return;
    let key: string | null = null;
    if (await this.task.run(async () => (key = (await this.service.newKey(channel.id)).apiKey))) {
      this.key.set(key);
      this.channels.reload();
    }
  }

  protected async toggle(channel: Channel): Promise<void> {
    if (
      await this.task.run(
        () => this.service.setEnabled(channel.id, channel.isDisabled),
        channel.isDisabled ? 'Canal ligado.' : 'Canal desligado.',
      )
    )
      this.channels.reload();
  }
}
