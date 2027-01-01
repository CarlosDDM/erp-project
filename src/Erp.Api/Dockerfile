# Gere a imagem a partir da raiz do repositório, usando src como contexto:
#   docker build -f src/Erp.Api/Dockerfile -t erp-api src
# Veja https://aka.ms/customizecontainer para a depuração em contêiner pelo Visual Studio.

# Esta fase é usada durante a execução no VS no modo rápido (Padrão para a configuração de Depuração)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# Esta fase é usada para compilar o projeto de serviço
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Só os projetos primeiro, para reaproveitar o cache do restore enquanto as dependências não mudarem.
COPY ["Erp.Api/Erp.Api.csproj", "Erp.Api/"]
COPY ["Erp.Application/Erp.Application.csproj", "Erp.Application/"]
COPY ["Erp.Domain/Erp.Domain.csproj", "Erp.Domain/"]
COPY ["Erp.Infra.Data/Erp.Infra.Data.csproj", "Erp.Infra.Data/"]
COPY ["Erp.Infra.Ioc/Erp.Infra.Ioc.csproj", "Erp.Infra.Ioc/"]
RUN dotnet restore "Erp.Api/Erp.Api.csproj"
COPY . .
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
ENTRYPOINT ["dotnet", "Erp.Api.dll"]
