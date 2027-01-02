# Publicar no IIS

O sistema são três **sites**, cada um com o seu pool e a sua porta (ou o seu domínio). Parar, atualizar ou quebrar um não afeta os outros.

| Site        | Porta de exemplo | Projeto                   | Pool            |
| ----------- | ---------------- | ------------------------- | --------------- |
| Gerencial   | 80               | `src/Erp.Api`             | ERP-Gerencial   |
| PDV         | 8081             | `src/Erp.Pdv.Api`         | ERP-PDV         |
| Conferência | 8082             | `src/Erp.Conferencia.Api` | ERP-Conferencia |

Cada um é publicado na raiz do próprio site: não os coloque como aplicações dentro de outro, porque as telas procuram os arquivos e a API a partir de `/`. As portas são de exemplo: use as que quiser, ou o mesmo número com um domínio para cada um.

Este guia ainda não foi executado em um IIS. A publicação e o funcionamento de cada um no seu endereço foram conferidos com o servidor do próprio .NET.

## 1. Preparar o servidor (uma vez)

1. Ative o IIS (no Windows Server, a função "Servidor Web"; no Windows comum, "Ativar ou desativar recursos do Windows").
2. Instale o **Hosting Bundle do .NET 11** (em https://dotnet.microsoft.com/download/dotnet/11.0), depois do IIS. Rode `iisreset`.
3. No banco PostgreSQL, deixe o usuário do sistema pronto.

## 2. Gerar os arquivos (na máquina de desenvolvimento)

Na raiz do repositório:

```powershell
cd web/gerencial;   npm ci; npm run build; cd ../..
cd web/pdv;         npm ci; npm run build; cd ../..
cd web/conferencia; npm ci; npm run build; cd ../..
dotnet publish src/Erp.Api             -c Release -o publicar/gerencial
dotnet publish src/Erp.Pdv.Api         -c Release -o publicar/pdv
dotnet publish src/Erp.Conferencia.Api -c Release -o publicar/conferencia
Copy-Item web/gerencial/dist/browser   publicar/gerencial/wwwroot   -Recurse
Copy-Item web/pdv/dist/browser         publicar/pdv/wwwroot         -Recurse
Copy-Item web/conferencia/dist/browser publicar/conferencia/wwwroot -Recurse
```

As telas de cada serviço são um projeto à parte em `web/`, e usam o pacote `web/comum`: para gerar um, bastam a pasta dele e a `web/comum`.

Apague a pasta `publicar` antes de gerar de novo. Cada publicação já traz o `web.config`.

Os três levam uma cópia de `src/Erp.Api/appsettings.json`, com a conexão do banco e o acesso ao S3 (a Conferência não usa o S3). Confira os valores de produção nas três pastas, ou defina no servidor as variáveis de ambiente `ConnectionStrings__DefaultConnection` e `AWS__S3__...`, que valem para todos. Os três usam o mesmo banco. Quem lê essas pastas lê as senhas: dê acesso só aos administradores e às contas dos pools.

## 3. Atualizar o banco

Nenhum serviço aplica migration ao iniciar. Gere o script e rode-o no banco antes de subir a versão nova:

```powershell
dotnet tool restore
dotnet ef migrations script --idempotent --project src/Erp.Infra.Data --startup-project src/Erp.Api -o migracao.sql
psql -h SERVIDOR -U USUARIO -d BANCO -f migracao.sql
```

Faça uma cópia do banco antes.

**Esta versão tem a migration `AddGoodsReceipts`** (entrada de mercadoria com conferência). Aplique-a antes de subir a versão: sem ela, a versão nova não funciona, nos três serviços. As compras já registradas ficam como estão e continuam na lista, em **Estoque, Entradas, Compras sem nota**. A conferência antes de entrar no estoque começa **ligada**; para desligar, use Configurações, Opções.

**A versão anterior tinha a migration `AddProductPackagings`** (caixas, fardos e múltiplos de venda). Sem ela, a versão nova não funciona. Ela não muda nenhuma venda já feita: as linhas antigas viram vendas avulsas. Cria também a tabela `Barcodes` e os gatilhos que não deixam um código de barras se repetir entre produtos e embalagens.

**Antes dela veio a `AddCashOptions`.** Ela cria a tabela das opções e muda o caixa: sem ela, a versão nova não funciona. Os caixas que já existem continuam com contagem. Nas lojas, as duas opções do caixa começam **desligadas**: quem quer continuar informando o dinheiro na abertura e contando no fechamento liga em Configurações, Opções, logo depois de atualizar.

## 4. Criar os pools e os sites (uma vez)

No Gerenciador do IIS:

1. Em **Pools de Aplicativos**, crie `ERP-PDV`, `ERP-Gerencial` e `ERP-Conferencia`, os três com **Versão do CLR .NET: Sem Código Gerenciado**. Não use o mesmo pool para dois sites.
2. Copie `publicar/pdv`, `publicar/gerencial` e `publicar/conferencia` para o servidor, por exemplo em `C:\erp\pdv`, `C:\erp\gerencial` e `C:\erp\conferencia`.
3. Em **Sites**, escolha **Adicionar Site**: nome `ERP Gerencial`, pool `ERP-Gerencial`, pasta `C:\erp\gerencial`, porta 80. Repita para `ERP PDV`, pool `ERP-PDV`, pasta `C:\erp\pdv`, porta 8081, e para `ERP Conferencia`, pool `ERP-Conferencia`, pasta `C:\erp\conferencia`, porta 8082. Se a porta 80 já é do `Default Web Site`, pare-o ou use outra.
4. Dê leitura nas pastas a `IIS AppPool\ERP-PDV`, `IIS AppPool\ERP-Gerencial` e `IIS AppPool\ERP-Conferencia`, cada um na sua.
5. Libere as portas no Firewall do Windows para a rede da loja e configure o HTTPS em cada site. O celular ou coletor de quem confere precisa alcançar o endereço da Conferência pela rede da loja.

Confira: `http://servidor/api/status`, `http://servidor:8081/api/status` e `http://servidor:8082/api/status` respondem `Healthy`. Depois abra `http://servidor/` no escritório, `http://servidor:8081/` nos caixas e `http://servidor:8082/` no aparelho de quem confere. Nos caixas, se quiser, instale o programa do PDV: `docs/pdv-instalado.md`.

### Quem já publicou em /gerencial e /pdv

A versão nova não funciona dentro de um caminho. Remova as duas aplicações do site antigo e crie os sites acima, com os mesmos pools para o Gerencial e o PDV (a Conferência é nova). Antes, feche no PDV as vendas em andamento e resolva o que estiver pedindo "Conferir de novo": o que o navegador guarda não passa de um endereço para outro, e cada caixa escolhe loja e operador de novo. Nos canais, copie o **Endereço de entrega do webhook** novo para o WooCommerce.

## 5. Integrações: o que o Gerencial precisa a mais

O Gerencial processa em segundo plano os pedidos que chegam dos canais. O IIS, por padrão, desliga uma aplicação parada há 20 minutos e só a sobe na próxima chamada: com isso, um pedido já recebido ficaria esperando.

1. Ative a função **Inicialização de Aplicativos** (Application Initialization) do IIS.
2. No pool `ERP-Gerencial`, em **Configurações Avançadas**: **Modo de Início** = `AlwaysRunning` e **Tempo Ocioso Limite (minutos)** = `0`.
3. No site `ERP Gerencial`, em **Gerenciar Site, Configurações Avançadas**: **Pré-carregamento Habilitado** = `True`.

Crie a pasta das chaves que cifram os segredos dos webhooks, fora das pastas de publicação, só para o pool e os administradores:

```powershell
New-Item -ItemType Directory C:\ProgramData\Erp\chaves-integracao -Force
icacls C:\ProgramData\Erp\chaves-integracao /inheritance:r /grant "IIS AppPool\ERP-Gerencial:(OI)(CI)M" /grant "*S-1-5-32-544:(OI)(CI)F" /grant "*S-1-5-18:(OI)(CI)F"
```

Inclua essa pasta na cópia de segurança, junto com o banco. Para usar outra, defina `Integrations__KeysPath`. Detalhes em `docs/integracoes.md`.

**Antes de expor o servidor à internet**, leia em `docs/integracoes.md` como liberar de fora só `/api/integracao/` do Gerencial. As demais rotas não têm login.

## 6. Atualizar só um

Exemplo do Gerencial, com o PDV vendendo normalmente:

1. Gere os arquivos só dele (passo 2).
2. Pare o pool `ERP-Gerencial` e espere o processo sair.
3. Substitua o conteúdo de `C:\erp\gerencial`, mantendo o `appsettings.json` se você o ajustou no servidor.
4. Inicie o pool.

Para o PDV é igual, com o pool `ERP-PDV`, e para a Conferência, com o pool `ERP-Conferencia`.

Depois de atualizar o Gerencial, confira na loja virtual se o webhook continua **Ativo** (WooCommerce, Configurações, Avançado, Webhooks). Com o pool parado o WooCommerce recebe erro e, depois de algumas falhas seguidas, desliga o webhook sem avisar a loja.

Os três usam o mesmo banco e as mesmas regras. Se a versão nova tem migration, ou mudou uma regra de venda, estoque, caixa ou conferência, atualize os três. Uma migration que remove ou renomeia coluna quebra o serviço que ficou na versão antiga.

## Quando algo não abre

- **500.19 ou 500.31**: falta o Hosting Bundle, ou ele foi instalado antes do IIS (reinstale).
- **503**: o pool está parado.
- **500.30**: o serviço não subiu. Veja o Visualizador de Eventos, em Logs do Windows, Aplicativo; para mais detalhe, ligue `stdoutLogEnabled` no `web.config` e desligue depois.
