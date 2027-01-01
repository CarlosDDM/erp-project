import { APIRequestContext, expect } from '@playwright/test';
import { createHmac } from 'node:crypto';
import pg from 'pg';
import { Erp, Store } from './base';

export const SECRET = 'segredo-de-teste-0123456789';

export interface Channel {
  id: number;
  name: string;
  key: string;
  publicId: string;
}

export interface Status {
  number: string;
  status: string;
  needsReview: boolean;
  saleId: number | null;
  errors: { code: string; message: string; fix: string; line: number | null }[];
  warnings: { code: string; message: string }[];
}

/** Um canal da loja, com chave, segredo do webhook e o pagamento "pix" e "cod" configurados. */
export async function channel(
  erp: Erp,
  store: Store,
  type: 'Ecommerce' | 'SalesForce' = 'Ecommerce',
): Promise<Channel> {
  const name = `${type === 'Ecommerce' ? 'Loja virtual' : 'Vendedores'} ${store.code}${Math.floor(Math.random() * 1e4)}`;
  const saved = await erp.send<{ id: number; apiKey: string }>('post', 'saleschannel', {
    name,
    type,
    companyId: store.companyId,
    userId: store.userId,
    payments: [
      { externalCode: 'pix', method: 'Pix' },
      { externalCode: 'cod', method: 'Cash' },
    ],
  });
  await erp.send('put', `saleschannel/${saved.id}/secret`, { secret: SECRET });
  return { id: saved.id, name, key: saved.apiKey, publicId: saved.apiKey.split('_')[1] };
}

export class Outside {
  constructor(
    private readonly request: APIRequestContext,
    readonly channel: Channel,
  ) {}

  private headers = () => ({ 'X-Api-Key': this.channel.key });

  send(order: object) {
    return this.request.post('/gerencial/api/integracao/v1/pedidos', {
      headers: this.headers(),
      data: order,
    });
  }

  get(path: string) {
    return this.request.get(`/gerencial/api/integracao/v1/${path}`, { headers: this.headers() });
  }

  cancel(number: string) {
    return this.request.post(`/gerencial/api/integracao/v1/pedidos/${number}/cancelar`, {
      headers: this.headers(),
      data: { reason: 'Cliente desistiu' },
    });
  }

  async status(number: string): Promise<Status> {
    const answer = await this.get(`pedidos/${number}`);
    expect(answer.ok(), `${number}: ${answer.status()}`).toBeTruthy();
    return (await answer.json()) as Status;
  }

  /** Espera o pedido sair da fila. */
  async processed(number: string): Promise<Status> {
    let last!: Status;
    await expect
      .poll(async () => (last = await this.status(number)).status, { timeout: 30_000 })
      .not.toBe('Received');
    return last;
  }

  /** Um aviso do WooCommerce, assinado como ele assina: sobre os bytes do corpo. */
  webhook(topic: string, body: string, signature = sign(body)) {
    return this.request.post(`/gerencial/api/integracao/woocommerce/${this.channel.publicId}`, {
      headers: {
        'Content-Type': 'application/json',
        'X-WC-Webhook-Topic': topic,
        'X-WC-Webhook-Signature': signature,
        'X-WC-Webhook-Delivery-ID': Math.random().toString(16).slice(2),
      },
      data: body,
    });
  }
}

export const sign = (body: string, secret = SECRET): string =>
  createHmac('sha256', secret).update(body, 'utf8').digest('base64');

export const order = (number: string, barcode: string, quantity = 1, price = 10) => ({
  number,
  status: 'Paid',
  paymentMethod: 'pix',
  total: quantity * price,
  buyer: { name: 'Maria Conceição', email: 'maria@exemplo.com' },
  items: [{ code: '1', barcode, name: 'Item', quantity, unitPrice: price }],
});

/** Um pedido como o WooCommerce manda, com aspas e acentos. */
export function wooOrder(
  id: number,
  barcode: string,
  options: { status?: string; quantity?: number; price?: number; modified?: string } = {},
): string {
  const {
    status = 'processing',
    quantity = 2,
    price = 10,
    modified = '2027-01-01T15:00:00',
  } = options;
  const total = (quantity * price).toFixed(2);
  return JSON.stringify({
    id,
    number: `WC-${id}`,
    status,
    currency: 'BRL',
    date_modified_gmt: modified,
    total: (quantity * price + 12.5).toFixed(2),
    shipping_total: '12.50',
    shipping_tax: '0.00',
    payment_method: 'pix',
    payment_method_title: 'Pix "instantâneo"',
    billing: {
      first_name: 'João "Zé"',
      last_name: 'Conceição & Filhos',
      email: 'joao@exemplo.com',
      phone: '(11) 99999-0000',
      address_1: 'Rua das Acácias, 10 – fundos',
      city: 'São Paulo',
      state: 'SP',
      postcode: '01000-000',
    },
    customer_note: 'Deixar com o porteiro — não tocar a campainha. </script> \\ fim',
    line_items: [
      {
        id: 1,
        name: 'Café "Especial" 500 g',
        product_id: 10,
        variation_id: 0,
        quantity,
        subtotal: total,
        subtotal_tax: '0.00',
        total,
        total_tax: '0.00',
        sku: 'CAFE-500',
        global_unique_id: barcode,
        price,
      },
    ],
    fee_lines: [],
    refunds: [],
  });
}

export async function database(request: APIRequestContext): Promise<pg.Client> {
  const client = new pg.Client(await (await request.get('/__teste/banco')).json());
  await client.connect();
  return client;
}
