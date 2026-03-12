# ─── Stage 1: Build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar solution e project files para restaurar dependências (cache layer)
COPY Mytril.Identity.slnx .
COPY src/Mytril.Identity.Domain/Mytril.Identity.Domain.csproj             src/Mytril.Identity.Domain/
COPY src/Mytril.Identity.Application/Mytril.Identity.Application.csproj   src/Mytril.Identity.Application/
COPY src/Mytril.Identity.Infrastructure/Mytril.Identity.Infrastructure.csproj src/Mytril.Identity.Infrastructure/
COPY src/Mytril.Identity.Api/Mytril.Identity.Api.csproj                   src/Mytril.Identity.Api/

RUN dotnet restore src/Mytril.Identity.Api/Mytril.Identity.Api.csproj

# Copiar restante do código-fonte
COPY src/ src/

RUN dotnet publish src/Mytril.Identity.Api/Mytril.Identity.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

# ─── Stage 2: Runtime ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Usuário não-root
RUN addgroup --gid 1001 --system appgroup \
 && adduser  --uid 1001 --system --ingroup appgroup appuser

COPY --from=build --chown=appuser:appgroup /app/publish .

USER appuser

EXPOSE 8080

ENTRYPOINT ["dotnet", "Mytril.Identity.Api.dll"]
