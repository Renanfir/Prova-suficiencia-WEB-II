# ---------------------------------------------------------------------------
# Imagem multi-stage da API. Opcional no enunciado: existe para permitir subir
# banco + API com um unico comando (docker compose --profile completo up -d).
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS compilacao
WORKDIR /origem

# Restore em uma camada separada aproveita o cache do Docker quando so o codigo muda.
# O Directory.Build.props precisa vir junto: e ele que define o TargetFramework de
# todos os projetos, e sem ele o restore falha por framework nao informado.
COPY RestAPIFurb.sln Directory.Build.props ./
COPY src/RestAPIFurb.Dominio/RestAPIFurb.Dominio.csproj src/RestAPIFurb.Dominio/
COPY src/RestAPIFurb.Aplicacao/RestAPIFurb.Aplicacao.csproj src/RestAPIFurb.Aplicacao/
COPY src/RestAPIFurb.Infraestrutura/RestAPIFurb.Infraestrutura.csproj src/RestAPIFurb.Infraestrutura/
COPY src/RestAPIFurb.Api/RestAPIFurb.Api.csproj src/RestAPIFurb.Api/
COPY tests/RestAPIFurb.Testes/RestAPIFurb.Testes.csproj tests/RestAPIFurb.Testes/
RUN dotnet restore src/RestAPIFurb.Api/RestAPIFurb.Api.csproj

COPY . .
RUN dotnet publish src/RestAPIFurb.Api/RestAPIFurb.Api.csproj -c Release -o /publicacao /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS execucao
WORKDIR /aplicacao
COPY --from=compilacao /publicacao ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "RestAPIFurb.Api.dll"]
