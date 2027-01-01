# Publicar no IIS

O sistema são dois **sites**, cada um com o seu pool e a sua porta (ou o seu domínio). Parar, atualizar ou quebrar um não afeta o outro.

| Site      | Porta de exemplo | Projeto           | Pool          |
| --------- | ---------------- | ----------------- | ------------- |
| Gerencial | 80               | `src/Erp.Api`     | ERP-Gerencial |
| PDV       | 8081             | `src/Erp.Pdv.Api` | ERP-PDV       |

Cada um é publicado na raiz do próprio site: não os coloque como aplicações dentro de outro, porque as telas procuram os arquivos e a API a partir de `/`. As portas são de exemplo: use as que quiser, ou o mesmo número com um domínio para cada um.

Este guia ainda não foi executado em um IIS. A publicação e o funcionamento de cada um no seu endereço foram conferidos com o servidor do próprio .NET.

## 1. Preparar o servidor (uma vez)

1. Ative o IIS (no Windows Server, a função "Servidor Web"; no Windows comum, "Ativar ou desativar recursos do Windows").
2. Instale o **Hosting Bundle do .NET 11** (em https://dotnet.microsoft.com/download/dotnet/11.0), depois do IIS. Rode `iisreset`.
3. No banco PostgreSQL, deixe o usuário do sistema pronto.

## 2. Gerar os arquivos (na máquina de desenvolvimento)

Na raiz do repositório:

```powershell
cd web; npm ci; npm run build; cd ..
dotnet publish src/Erp.Api     -c Release -o publicar/gerencial
dotnet publish src/Erp.Pdv.Api -c Release -o publicar/pdv
Copy-Item web/dist/gerencial/browser publicar/gerencial/wwwroot -Recurse
Copy-Item web/dist/pdv/browser       publicar/pdv/wwwroot       -Recurse
```

Apague a pasta `publicar` antes de gerar de novo. Cada publicação já traz o `web.config`.

Os dois levam uma cópia de `src/Erp.Api/appsettings.json`, com a conexão do banco e o acesso ao S3. Confira os valores de produção nas duas pastas, ou defina no servidor as variáveis de ambiente `ConnectionStrings__DefaultConnection` e `AWS__S3__...`, que valem para os dois. Quem lê essas pastas lê as senhas: dê acesso só aos administradores e às contas dos pools.

## 3. Atualizar o banco

Nenhum serviço aplica migration ao iniciar. Gere o script e rode-o no banco antes de subir a versão nova:

```powershell
dotnet tool restore
dotnet ef migrations script --idempotent --project src/Erp.Infra.Data --startup-project src/Erp.Api -o migracao.sql
psql -h SERVIDOR -U USUARIO -d BANCO -f migracao.sql
```

Faça uma cópia do banco antes.

**Esta versão tem a migration `AddProductPackagings`** (caixas, fardos e múltiplos de venda). Sem ela, a versão nova não funciona, nos dois serviços. Ela não muda nenhuma venda já feita: as linhas antigas viram vendas avulsas. Cria também a tabela `Barcodes` e os gatilhos que não deixam um código de barras se repetir entre produtos e embalagens.

**A versão anterior tinha uma migration (`AddCashOptions`).** Ela cria a tabela das opções e muda o caixa: sem ela, a versão nova não funciona, nos dois serviços. Os caixas que já existem continuam com contagem. Nas lojas, as duas opções do caixa começam **desligadas**: quem quer continuar informando o dinheiro na abertura e contando no fechamento liga em Configurações, Opções, logo depois de atualizar.

## 4. Criar os pools e os sites (uma vez)

No Gerenciador do IIS:

1. Em **Pools de Aplicativos**, crie `ERP-PDV` e `ERP-Gerencial`, os dois com **Versão do CLR .NET: Sem Código Gerenciado**. Não use o mesmo pool para os dois.
2. Copie `publicar/pdv` e `publicar/gerencial` para o servidor, por exemplo em `C:\erp\pdv` e `C:\erp\gerencial`.
3. Em **Sites**, escolha **Adicionar Site**: nome `ERP Gerencial`, pool `ERP-Gerencial`, pasta `C:\erp\gerencial`, porta 80. Repita para `ERP PDV`, pool `ERP-PDV`, pasta `C:\erp\pdv`, porta 8081. Se a porta 80 já é do `Default Web Site`, pare-o ou use outra.
4. Dê leitura nas pastas a `IIS AppPool\ERP-PDV` e `IIS AppPool\ERP-Gerencial`, cada um na sua.
5. Libere as portas no Firewall do Windows para a rede da loja e configure o HTTPS em cada site.

Confira: `http://servidor/api/status` e `http://servidor:8081/api/status` respondem `Healthy`. Depois abra `http://servidor/` no escritório e `http://servidor:8081/` nos caixas. Nos caixas, se quiser, instale o programa do PDV: `docs/pdv-instalado.md`.

### Quem já publicou em /gerencial e /pdv

A versão nova não funciona dentro de um caminho. Remova as duas aplicações do site antigo e crie os dois sites acima, com os mesmos pools. Antes, feche no PDV as vendas em andamento e resolva o que estiver pedindo "Conferir de novo": o que o navegador guarda não passa de um endereço para outro, e cada caixa escolhe loja e operador de novo. Nos canais, copie o **Endereço de entrega do webhook** novo para o WooCommerce.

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

Para o PDV é igual, com o pool `ERP-PDV`.

Depois de atualizar o Gerencial, confira na loja virtual se o webhook continua **Ativo** (WooCommerce, Configurações, Avançado, Webhooks). Com o pool parado o WooCommerce recebe erro e, depois de algumas falhas seguidas, desliga o webhook sem avisar a loja.

Os dois usam o mesmo banco e as mesmas regras. Se a versão nova tem migration, ou mudou uma regra de venda, estoque ou caixa, atualize os dois. Uma migration que remove ou renomeia coluna quebra o serviço que ficou na versão antiga.

## Quando algo não abre

- **500.19 ou 500.31**: falta o Hosting Bundle, ou ele foi instalado antes do IIS (reinstale).
- **503**: o pool está parado.
- **500.30**: o serviço não subiu. Veja o Visualizador de Eventos, em Logs do Windows, Aplicativo; para mais detalhe, ligue `stdoutLogEnabled` no `web.config` e desligue depois.
