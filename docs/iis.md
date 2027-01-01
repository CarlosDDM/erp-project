# Publicar no IIS

O sistema são duas aplicações no mesmo site, cada uma com o seu pool. Parar, atualizar ou quebrar uma não afeta a outra.

| Aplicação  | Endereço     | Projeto           | Pool           |
| ---------- | ------------ | ----------------- | -------------- |
| Gerencial  | `/gerencial` | `src/Erp.Api`     | ERP-Gerencial  |
| PDV        | `/pdv`       | `src/Erp.Pdv.Api` | ERP-PDV        |

Os nomes `gerencial` e `pdv` são obrigatórios: as telas foram geradas para esses endereços.

Este guia ainda não foi executado em um IIS. A publicação e o funcionamento dos dois publicados em `/pdv` e `/gerencial` foram conferidos com o servidor do próprio .NET.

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

## 4. Criar os pools e as aplicações (uma vez)

No Gerenciador do IIS:

1. Em **Pools de Aplicativos**, crie `ERP-PDV` e `ERP-Gerencial`, os dois com **Versão do CLR .NET: Sem Código Gerenciado**. Não use o mesmo pool para os dois.
2. Copie `publicar/pdv` e `publicar/gerencial` para o servidor, por exemplo em `C:\erp\pdv` e `C:\erp\gerencial`.
3. No site (pode ser o `Default Web Site`), clique com o botão direito e escolha **Adicionar Aplicativo**: alias `pdv`, pool `ERP-PDV`, pasta `C:\erp\pdv`. Repita com `gerencial`.
4. Dê leitura nas pastas a `IIS AppPool\ERP-PDV` e `IIS AppPool\ERP-Gerencial`, cada um na sua.
5. Configure o HTTPS no site.

Confira: `https://servidor/pdv/api/status` e `https://servidor/gerencial/api/status` respondem `Healthy`. Depois abra `https://servidor/gerencial/`.

## 5. Integrações: o que o Gerencial precisa a mais

O Gerencial processa em segundo plano os pedidos que chegam dos canais. O IIS, por padrão, desliga uma aplicação parada há 20 minutos e só a sobe na próxima chamada: com isso, um pedido já recebido ficaria esperando.

1. Ative a função **Inicialização de Aplicativos** (Application Initialization) do IIS.
2. No pool `ERP-Gerencial`, em **Configurações Avançadas**: **Modo de Início** = `AlwaysRunning` e **Tempo Ocioso Limite (minutos)** = `0`.
3. Na aplicação `gerencial`, em **Configurações Avançadas**: **Pré-carregamento Habilitado** = `True`.

Crie a pasta das chaves que cifram os segredos dos webhooks, fora das pastas de publicação, só para o pool e os administradores:

```powershell
New-Item -ItemType Directory C:\ProgramData\Erp\chaves-integracao -Force
icacls C:\ProgramData\Erp\chaves-integracao /inheritance:r /grant "IIS AppPool\ERP-Gerencial:(OI)(CI)M" /grant "*S-1-5-32-544:(OI)(CI)F" /grant "*S-1-5-18:(OI)(CI)F"
```

Inclua essa pasta na cópia de segurança, junto com o banco. Para usar outra, defina `Integrations__KeysPath`. Detalhes em `docs/integracoes.md`.

**Antes de expor o servidor à internet**, leia em `docs/integracoes.md` como liberar de fora só `/gerencial/api/integracao/`. As demais rotas não têm login.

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
- **503**: o pool está parado. É o que a tela de um serviço vê quando o outro está parado, e ela avisa.
- **500.30**: o serviço não subiu. Veja o Visualizador de Eventos, em Logs do Windows, Aplicativo; para mais detalhe, ligue `stdoutLogEnabled` no `web.config` e desligue depois.
