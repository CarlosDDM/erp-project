# Integrações: pedidos de lojas virtuais e vendedores

O serviço Gerencial recebe pedidos de fora do PDV, guarda cada um antes de conferir e, quando está tudo certo, cria a venda e baixa o estoque. O que falha fica guardado com o motivo, na tela **Integrações**.

## Antes de ligar na internet

**Fora da entrada das integrações, o sistema não tem login.** Quem alcança o Gerencial ou o PDV cria canal, troca chave, cancela venda, ajusta estoque e lê dados de compradores, sem senha.

Da internet, deixe acessível **só** o caminho `/api/integracao/` do Gerencial. Ele exige a chave do canal ou, no WooCommerce, a assinatura do aviso. Todo o resto do Gerencial, e o PDV inteiro, devem responder apenas à rede da loja.

### Como restringir no IIS

Uma forma é o módulo **URL Rewrite** com uma regra global, que não é apagada quando uma aplicação é publicada de novo. Em `%windir%\System32\inetsrv\config\applicationHost.config`, dentro de `<system.webServer>`:

```xml
<rewrite>
  <globalRules>
    <rule name="ERP: de fora, só a integração" stopProcessing="true">
      <match url=".*" />
      <conditions logicalGrouping="MatchAll">
        <add input="{APP_POOL_ID}" pattern="^ERP-(Gerencial|PDV)$" />
        <add input="{REMOTE_ADDR}" pattern="^(127\.|10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.|::1$)" negate="true" />
        <add input="{URL}" pattern="^/api/integracao/" negate="true" />
      </conditions>
      <action type="CustomResponse" statusCode="403" statusReason="Forbidden" statusDescription="Forbidden" />
    </rule>
  </globalRules>
</rewrite>
```

Ajuste os endereços para a rede da loja. Se houver um proxy ou roteador que troque o endereço de quem chama por um da rede interna, a regra não protege nada: nesse caso, faça o filtro no proxy, encaminhando de fora só `/api/integracao/`, e só para o site do Gerencial.

**Esta regra não foi testada em um IIS.** Depois de configurar, confira de fora da rede (pelo 4G do celular, por exemplo): `https://seu-dominio/api/SalesChannel` deve responder 403, e `https://seu-dominio/api/integracao/v1/produtos` deve responder 401.

## Preparar o servidor

1. **Banco:** aplique as migrations antes de subir a versão nova (`docs/iis.md`, passo 3). As integrações pedem `AddOrderOrigin` e `AddIntegrations`; as versões seguintes têm as próprias (`docs/iis.md`, passo 3). A versão nova não funciona com o banco antigo, nos dois serviços.
2. **Processamento em segundo plano:** o pool do Gerencial precisa ficar sempre no ar (`docs/iis.md`, passo 5). O PDV não processa pedidos.
3. **Chaves de proteção:** veja abaixo.

### Chaves de proteção

O segredo do webhook precisa ser lido de volta para conferir cada aviso, então é gravado cifrado (ASP.NET Data Protection). As chaves que o decifram ficam em uma pasta **fora** da aplicação:

- Windows: `%ProgramData%\Erp\chaves-integracao` (em geral `C:\ProgramData\Erp\chaves-integracao`).
- Outro lugar, ou Linux: defina `Integrations__KeysPath`. A imagem Docker usa `/var/lib/erp/chaves-integracao`; monte um volume nela.

A conta do serviço precisa de leitura e escrita nessa pasta. Os arquivos de chave **não** são cifrados em disco: quem lê a pasta e o banco lê os segredos. Restrinja a pasta ao pool e aos administradores (comando em `docs/iis.md`).

**Cópia de segurança:** copie a pasta junto com o banco. Se ela se perder, ou se o banco for para outro servidor sem ela, a tela Canais mostra "Informe o segredo de novo", o aviso do WooCommerce responde 503 e é preciso cadastrar o segredo outra vez em cada canal. As chaves de API não dependem dela.

### Ajustes opcionais

| Variável | Padrão | O que é |
|---|---|---|
| `Integrations__KeysPath` | ver acima | Pasta das chaves de proteção |
| `Integrations__RequestsPerMinute` | 300 | Chamadas por minuto, por canal, na entrada dos serviços |
| `Integrations__WebhookRequestsPerMinute` | 1200 | Avisos do WooCommerce por minuto, por canal |
| `Integrations__Worker` | `true` | `false` recebe os pedidos sem processar |

## Canais

Em **Integrações, Canais**, cada origem tem nome, tipo (loja virtual ou força de vendas), loja que atende, responsável pelas vendas e o mapa das formas de pagamento.

- A **chave** aparece uma única vez, ao criar ou trocar. Só o resumo dela é gravado. Trocar invalida a anterior na hora.
- O **segredo do webhook** é informado por você (ou gerado na tela) e não volta a ser mostrado.
- **Forma de pagamento:** o canal manda um código (`pix`, `bacs`, `cod`, ...). Cada código precisa estar ligado a dinheiro, Pix, débito ou crédito; sem isso o pedido fica com erro, e a mensagem mostra o código que veio.
- **Desligar** um canal recusa a chave dele (401). Avisos do WooCommerce continuam sendo guardados, parados com o erro "canal desligado", para nada se perder; um cancelamento de venda já feita ainda é aplicado.

## Como um pedido é processado

1. É gravado como chegou e a resposta volta na hora. O processamento vem em seguida, em segundo plano.
2. O mesmo número no mesmo canal é sempre o mesmo pedido: repetir não cria outra venda.
3. A conferência olha tudo e aponta todos os erros de uma vez.
4. Sem erro, a venda é criada e o estoque baixado na mesma gravação. Venda de canal não usa caixa, não entra na conferência de caixa e aparece em Vendas e nos relatórios.
5. Frete e taxas ficam no pedido recebido e **não** entram no valor da venda.
6. Falha passageira (por exemplo, o saldo mudou no mesmo instante) é repetida sozinha, com espera crescente, até 8 vezes. Erro de cadastro espera alguém corrigir e clicar em **Processar de novo**.

**Preço diferente do atual:** na loja virtual vale o preço cobrado, com aviso. Na força de vendas o pedido espera **aprovação** (um desconto também conta como preço diferente).

**Produto:** é procurado pelo `productId` (só na entrada dos serviços), depois pelo código de barras e depois pelo SKU, os dois comparados com o **código de barras** do cadastro. O cadastro aceita códigos de 8 a 20 caracteres.

**Embalagem:** se o código de barras ou o SKU for o de uma caixa ou fardo do cadastro, `quantity` e `unitPrice` são da
embalagem (2 caixas a 100,00), e o estoque baixa em unidades. Com `productId`, o código da caixa em `barcode` ou `sku`
escolhe a embalagem.

**Múltiplo de venda:** se o produto é vendido de 6 em 6, a soma das unidades dele no pedido (avulsas e em caixas)
precisa ser múltipla de 6; se não for, o pedido fica com o erro `QuantityNotMultiple`.

**Depois que virou venda**, ela não é alterada sozinha: se o pedido mudar no canal, for reembolsado ou voltar a ficar pago depois de cancelado, ele aparece como **Conferir**. Um cancelamento no canal cancela a venda e devolve o estoque, a não ser que já tenha devolução.

## Entrada dos outros serviços

Base: `https://seu-dominio/api/integracao/v1`. Toda chamada leva `X-Api-Key: <chave do canal>` e só enxerga o que é daquele canal e da loja dele. Nomes e textos em JSON, UTF-8, dinheiro com ponto e até 2 casas.

| Método e caminho | Para quê |
|---|---|
| `POST /pedidos` | Enviar um pedido novo ou uma mudança (corpo até 256 KB, 500 itens) |
| `GET /pedidos/{número}` | Situação, erros e avisos |
| `POST /pedidos/{número}/cancelar` | Cancelar (`{"reason": "..."}`, opcional) |
| `GET /produtos?page=1&pageSize=100&updatedSince=2027-01-01T00:00:00Z` | Produtos com preço e saldo da loja (até 200 por página) |

### Enviar um pedido

```http
POST /api/integracao/v1/pedidos
X-Api-Key: erp_0123456789abcdef0123456789abcdef_...
Content-Type: application/json

{
  "number": "PED-1001",
  "status": "Paid",
  "updatedAt": "2027-01-01T15:00:00Z",
  "paymentMethod": "pix",
  "total": 62.50,
  "shipping": 12.50,
  "fees": 0,
  "buyer": { "name": "Maria", "email": "maria@exemplo.com", "phone": "11 99999-0000", "address": "Rua A, 10" },
  "items": [
    { "code": "A1", "barcode": "7890000000017", "name": "Café 500 g", "quantity": 2, "unitPrice": 25.00, "discount": 0 }
  ]
}
```

- `number` (obrigatório, até 60): o seu número, único no canal.
- `status` (obrigatório): `AwaitingPayment`, `Paid`, `Canceled` ou `Refunded`. Só `Paid` gera venda.
- `updatedAt`: quando mudou no seu sistema. Uma entrega mais antiga que a já aplicada é ignorada; sem ele, vale a última que chegar.
- `total` precisa fechar com a soma dos itens (`quantidade × preço − desconto`), mais `shipping` e `fees`, com folga de 1 centavo.
- `currency`: só `BRL` (padrão).

Resposta **202**, também para pedido com erro de cadastro:

```json
{
  "number": "PED-1001",
  "status": "Received",
  "needsReview": false,
  "saleId": null,
  "receivedAt": "2027-01-01T15:00:01Z",
  "updatedAt": "2027-01-01T15:00:01Z",
  "errors": [],
  "warnings": []
}
```

Consulte `GET /pedidos/{número}` até sair de `Received`. Um pedido com erro:

```json
{
  "number": "PED-1001",
  "status": "Failed",
  "saleId": null,
  "errors": [
    {
      "code": "InsufficientStock",
      "message": "Café 500 g: o pedido quer 2 e a loja tem 1.",
      "fix": "Dê entrada no estoque da loja e processe de novo.",
      "line": 1,
      "productId": 12,
      "isWarning": false
    }
  ],
  "warnings": []
}
```

Situações: `Received` (na fila), `AwaitingPayment`, `AwaitingApproval`, `Failed`, `Completed` (virou venda), `Canceled`, `Rejected` (recusado na loja).

### Produtos

Cada item traz `id`, `name`, `brand`, `barcode`, `type` (`Unit`, `Kg`, `Lt`), `price` (nulo sem preço), `stock` (sempre em unidades), `blocked` (venda bloqueada na loja), `deleted`, `changedAt`, `saleMultiple` (nulo é de um em um) e `packagings` (as caixas e fardos à venda, com `name`, `units`, `barcode` e `price`). Custo e margem nunca saem. Com `updatedSince`, vêm só os que mudaram em cadastro, preço, saldo ou bloqueio, incluindo os excluídos (`deleted: true`).

### Respostas

| Código | Quando |
|---|---|
| 202 / 200 | Aceito / consultado |
| 400 | JSON inválido, sem número ou sem situação |
| 401 | Sem chave, chave errada ou trocada, canal desligado |
| 404 | Pedido não existe neste canal |
| 409 | A loja do canal está inativa (produtos) |
| 413 | Corpo grande demais |
| 429 | Muitas chamadas; espere o `Retry-After` |
| 503 | Não foi possível gravar; envie de novo |

## Códigos de erro

Os códigos não mudam; as mensagens podem mudar.

| Código | O que houve | O que fazer |
|---|---|---|
| `PayloadInvalid` | Há um valor que não dá para usar | Corrigir no canal e enviar de novo |
| `NoItems` | Pedido sem produtos | Conferir no canal |
| `ProductNotFound` | Código não está no cadastro | Cadastrar, ou pôr no produto o código do canal |
| `ProductWithoutPrice` | Produto sem preço na loja | Definir o preço |
| `PriceMismatch` | Força de vendas com preço diferente | Aprovar ou recusar |
| `InsufficientStock` | Saldo menor que o pedido | Dar entrada no estoque |
| `SaleBlocked` | Venda bloqueada na loja | Liberar ou recusar |
| `InvalidQuantity` | Quantidade fracionada em produto por unidade, zero ou negativa | Corrigir no canal ou o tipo do produto |
| `QuantityNotMultiple` | A soma das unidades não fecha o múltiplo de venda | Acertar no canal ou mudar o múltiplo no cadastro |
| `InvalidValue` | Preço ou desconto impossível | Corrigir no canal |
| `TotalMismatch` | O total não fecha com itens, frete e taxas | Conferir no canal; se preciso, vender à mão e descartar |
| `PaymentNotMapped` | Código de pagamento não configurado | Configurar no canal |
| `CurrencyNotSupported` | Moeda diferente de real | Recusar |
| `StoreUnavailable` | Loja do canal inativa | Reativar ou trocar a loja |
| `UserUnavailable` | Responsável inativo | Trocar o responsável |
| `ChannelDisabled` | Canal desligado | Ligar o canal |
| `TemporaryFailure` | Falhou várias vezes seguidas | Processar de novo |

Avisos (não impedem a venda): `PriceDifference`, e os que pedem conferência: `ChangedAfterSale`, `CanceledWithReturns`, `ReactivatedAfterCancel`, `RefundedInChannel`.

## WooCommerce, passo a passo

O WooCommerce só entrega para um endereço público com HTTPS (portas 80, 443 ou 8080; endereços de rede interna são recusados pelo WordPress).

1. No sistema, crie um canal do tipo **Loja virtual** e abra-o em **Integrações, Canais**.
2. Clique em **Gerar um segredo**, copie e clique em **Guardar o segredo**.
3. Copie o **Endereço de entrega do webhook**. Se a tela foi aberta pela rede interna, troque o começo pelo domínio público.
4. No WooCommerce, em **Configurações, Avançado, Webhooks**, crie **quatro** webhooks (um por assunto), todos com o mesmo endereço e o mesmo segredo:

| Nome | Status | Tópico | Versão da API |
|---|---|---|---|
| ERP pedido criado | Ativo | Pedido criado | WP REST API v3 |
| ERP pedido atualizado | Ativo | Pedido atualizado | WP REST API v3 |
| ERP pedido excluído | Ativo | Pedido excluído | WP REST API v3 |
| ERP pedido restaurado | Ativo | Pedido restaurado | WP REST API v3 |

5. Em cada produto do WooCommerce, preencha o campo **GTIN, UPC, EAN ou ISBN** com o código de barras do cadastro (ou use o SKU, se ele for igual ao código de barras e tiver pelo menos 8 caracteres).
6. Faça um pedido de teste e veja em **Integrações**. Se vier erro de pagamento, a mensagem mostra o código: configure-o no canal e processe de novo.

Situações do WooCommerce: `processing` e `completed` geram venda; `pending` e `on-hold` esperam; `cancelled`, `failed` e exclusão cancelam; `refunded` pede conferência. Situações criadas por plugins contam como pagas quando o pedido tem data de pagamento. Cupons viram desconto nos itens; taxa negativa é repartida entre os itens.

### Depois de atualizar o sistema

O WooCommerce **desliga** um webhook depois de algumas falhas seguidas (mais de 5), sem avisar a loja. Com o pool parado numa atualização, isso pode acontecer. Depois de atualizar:

1. Abra **Configurações, Avançado, Webhooks** e confira se os quatro estão **Ativos**. Se algum não estiver, ative e salve.
2. O WooCommerce não reenvia sozinho o que falhou. Abra os pedidos feitos no período e clique em **Atualizar** para mandá-los de novo; os que já tinham chegado não são duplicados.

O pedido com erro de cadastro responde sucesso ao WooCommerce, de propósito: o erro fica no sistema, e o webhook continua ativo.

## Dados pessoais

Nome, contato, endereço e o corpo original ficam no pedido recebido; não há cadastro de cliente. Não vão para os logs. A consulta do canal não os devolve, e a tela só busca o corpo original quando alguém pede para ver. Não há limpeza automática.
