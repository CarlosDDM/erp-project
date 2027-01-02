# Gere as imagens na raiz do repositório. Cada serviço leva a própria API e as próprias telas:
#   docker build -f src/Erp.Api/Dockerfile --target gerencial -t erp-gerencial .
#   docker build -f src/Erp.Api/Dockerfile --target pdv -t erp-pdv .
#   docker build -f src/Erp.Api/Dockerfile --target conferencia -t erp-conferencia .
# Cada imagem é um site próprio, com as telas na raiz: publique cada uma na sua porta ou no seu domínio.
# Veja https://aka.ms/customizecontainer para a depuração em contêiner pelo Visual Studio.

# Esta fase é usada durante a execução no VS no modo rápido (Padrão para a configuração de Depuração)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# As telas em Angular: um projeto por serviço, cada um só com ele e o pacote comum.
FROM node:24-alpine AS web-gerencial
WORKDIR /web/gerencial
COPY ["web/comum/package.json", "/web/comum/"]
COPY ["web/gerencial/package.json", "web/gerencial/package-lock.json", "./"]
RUN npm ci --no-audit --no-fund
COPY web/comum ../comum
COPY web/gerencial .
RUN npm run build

FROM node:24-alpine AS web-pdv
WORKDIR /web/pdv
COPY ["web/comum/package.json", "/web/comum/"]
COPY ["web/pdv/package.json", "web/pdv/package-lock.json", "./"]
RUN npm ci --no-audit --no-fund
COPY web/comum ../comum
COPY web/pdv .
RUN npm run build

FROM node:24-alpine AS web-conferencia
WORKDIR /web/conferencia
COPY ["web/comum/package.json", "/web/comum/"]
COPY ["web/conferencia/package.json", "web/conferencia/package-lock.json", "./"]
RUN npm ci --no-audit --no-fund
COPY web/comum ../comum
COPY web/conferencia .
RUN npm run build

# Esta fase é usada para compilar os projetos de serviço
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Só os projetos primeiro, para reaproveitar o cache do restore enquanto as dependências não mudarem.
COPY ["src/Erp.Api/Erp.Api.csproj", "Erp.Api/"]
COPY ["src/Erp.Pdv.Api/Erp.Pdv.Api.csproj", "Erp.Pdv.Api/"]
COPY ["src/Erp.Conferencia.Api/Erp.Conferencia.Api.csproj", "Erp.Conferencia.Api/"]
COPY ["src/Erp.Api.Common/Erp.Api.Common.csproj", "Erp.Api.Common/"]
COPY ["src/Erp.Application/Erp.Application.csproj", "Erp.Application/"]
COPY ["src/Erp.Domain/Erp.Domain.csproj", "Erp.Domain/"]
COPY ["src/Erp.Infra.Data/Erp.Infra.Data.csproj", "Erp.Infra.Data/"]
COPY ["src/Erp.Infra.Ioc/Erp.Infra.Ioc.csproj", "Erp.Infra.Ioc/"]
RUN dotnet restore "Erp.Api/Erp.Api.csproj" && dotnet restore "Erp.Pdv.Api/Erp.Pdv.Api.csproj" \
    && dotnet restore "Erp.Conferencia.Api/Erp.Conferencia.Api.csproj"
COPY src .

# Estas fases publicam os serviços a serem copiados para as fases finais
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "Erp.Api/Erp.Api.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM build AS publish-pdv
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "Erp.Pdv.Api/Erp.Pdv.Api.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM build AS publish-conferencia
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "Erp.Conferencia.Api/Erp.Conferencia.Api.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS pdv
WORKDIR /app
COPY --from=publish-pdv /app/publish .
COPY --from=web-pdv /web/pdv/dist/browser ./wwwroot
ENTRYPOINT ["dotnet", "Erp.Pdv.Api.dll"]

FROM base AS conferencia
WORKDIR /app
COPY --from=publish-conferencia /app/publish .
COPY --from=web-conferencia /web/conferencia/dist/browser ./wwwroot
ENTRYPOINT ["dotnet", "Erp.Conferencia.Api.dll"]

# A última fase é a usada sem --target, na produção ou quando executada no VS no modo normal
FROM base AS gerencial
# As chaves que cifram os segredos dos webhooks precisam sobreviver ao contêiner (veja docs/integracoes.md).
USER root
RUN mkdir -p /var/lib/erp/chaves-integracao && chown $APP_UID /var/lib/erp/chaves-integracao
USER $APP_UID
ENV Integrations__KeysPath=/var/lib/erp/chaves-integracao
VOLUME /var/lib/erp/chaves-integracao
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=web-gerencial /web/gerencial/dist/browser ./wwwroot
ENTRYPOINT ["dotnet", "Erp.Api.dll"]
