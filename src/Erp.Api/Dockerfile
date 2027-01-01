# Gere a imagem na raiz do repositório. Ela leva a API e as telas:
#   docker build -f src/Erp.Api/Dockerfile -t erp .
# Veja https://aka.ms/customizecontainer para a depuração em contêiner pelo Visual Studio.

# Esta fase é usada durante a execução no VS no modo rápido (Padrão para a configuração de Depuração)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# Esta fase gera as telas em Angular
FROM node:24-alpine AS web
WORKDIR /web
COPY ["web/package.json", "web/package-lock.json", "./"]
RUN npm ci --no-audit --no-fund
COPY web .
RUN npm run build

# Esta fase é usada para compilar o projeto de serviço
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Só os projetos primeiro, para reaproveitar o cache do restore enquanto as dependências não mudarem.
COPY ["src/Erp.Api/Erp.Api.csproj", "Erp.Api/"]
COPY ["src/Erp.Application/Erp.Application.csproj", "Erp.Application/"]
COPY ["src/Erp.Domain/Erp.Domain.csproj", "Erp.Domain/"]
COPY ["src/Erp.Infra.Data/Erp.Infra.Data.csproj", "Erp.Infra.Data/"]
COPY ["src/Erp.Infra.Ioc/Erp.Infra.Ioc.csproj", "Erp.Infra.Ioc/"]
RUN dotnet restore "Erp.Api/Erp.Api.csproj"
COPY src .
WORKDIR "/src/Erp.Api"
RUN dotnet build "Erp.Api.csproj" -c $BUILD_CONFIGURATION --no-restore

# Esta fase é usada para publicar o projeto de serviço a ser copiado para a fase final
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "Erp.Api.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

# Esta fase é usada na produção ou quando executada no VS no modo normal (padrão quando não está usando a configuração de Depuração)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=web /web/dist/web/browser ./wwwroot
ENTRYPOINT ["dotnet", "Erp.Api.dll"]
