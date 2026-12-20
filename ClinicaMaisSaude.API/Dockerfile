# Dockerfile da API (multi-stage). Contexto de build = raiz do repositório:
#   docker build -t clinica-api -f ClinicaMaisSaude.API/Dockerfile .
#
# NÃO contém segredos: toda config sensível (JwtConfig:Secret, ConnectionStrings,
# EmailConfig:*, Security:CodigoRecuperacaoPepper, GeminiAI:ApiKey) vem por variável
# de ambiente em runtime. Ver DEPLOY.md.

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore em camada própria (cacheia enquanto os .csproj não mudam).
COPY ClinicaMaisSaude.Domain/*.csproj ClinicaMaisSaude.Domain/
COPY ClinicaMaisSaude.Application/*.csproj ClinicaMaisSaude.Application/
COPY ClinicaMaisSaude.Infrastructure/*.csproj ClinicaMaisSaude.Infrastructure/
COPY ClinicaMaisSaude.API/*.csproj ClinicaMaisSaude.API/
RUN dotnet restore ClinicaMaisSaude.API/ClinicaMaisSaude.API.csproj

# Código + publish (self-contained=false; usa o runtime da imagem base). O openapi.json não é
# gerado aqui: ele já vem commitado em contrato/ (ADR 0013).
COPY . .
RUN dotnet publish ClinicaMaisSaude.API/ClinicaMaisSaude.API.csproj -c Release -o /app/publish --no-restore -p:OpenApiGenerateDocumentsOnBuild=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# QuestPDF (geração de PDF de relatórios) precisa do fontconfig no Linux; o tzdata traz a base
# de fusos do IANA, de onde sai o "America/Sao_Paulo" do relógio da clínica (Domain/Common/Relogio).
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 tzdata \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

# Kestrel escuta em 8080 (HTTP). Atrás de um proxy/faixa TLS do provedor.
# Plataformas que injetam $PORT: rode com ASPNETCORE_HTTP_PORTS=$PORT.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Roda sem root: o usuário "app" (UID $APP_UID = 1654) já vem na imagem base do .NET.
# A porta 8080 não exige privilégio, e a API não grava arquivos na pasta /app.
USER $APP_UID

ENTRYPOINT ["dotnet", "ClinicaMaisSaude.API.dll"]
