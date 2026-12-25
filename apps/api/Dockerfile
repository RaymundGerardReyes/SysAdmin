# syntax=docker/dockerfile:1.7

ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0-noble
ARG DOTNET_RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
ARG DOTNET_RUNTIME_DEPS_IMAGE=mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled

# ==============================================================================
# Stage 1: Restore & Deterministic Build
# ==============================================================================
FROM ${DOTNET_SDK_IMAGE} AS build
ARG VERSION_SUFFIX=""
ARG GIT_SHA="unknown"

WORKDIR /src

# Copy root build manifests first for deterministic layer caching
COPY global.json Directory.Build.props Directory.Packages.props VERSION ./
COPY apps/api/src/EduQuest.Domain/EduQuest.Domain.csproj apps/api/src/EduQuest.Domain/
COPY apps/api/src/EduQuest.Application/EduQuest.Application.csproj apps/api/src/EduQuest.Application/
COPY apps/api/src/EduQuest.Infrastructure/EduQuest.Infrastructure.csproj apps/api/src/EduQuest.Infrastructure/
COPY apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj apps/api/src/EduQuest.Migrations/
COPY apps/api/src/EduQuest.Api/EduQuest.Api.csproj apps/api/src/EduQuest.Api/

RUN dotnet restore apps/api/src/EduQuest.Api/EduQuest.Api.csproj --locked-mode 2>/dev/null \
    || dotnet restore apps/api/src/EduQuest.Api/EduQuest.Api.csproj

COPY apps/api/src/ apps/api/src/

RUN dotnet publish apps/api/src/EduQuest.Api/EduQuest.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    -p:CI=true \
    -p:VersionSuffix="${VERSION_SUFFIX}" \
    -p:SourceRevisionId="${GIT_SHA}"

# ==============================================================================
# Stage 2: Build Self-Contained EF Core 10 Idempotent Migration Bundle
# ==============================================================================
FROM build AS migrator-build
ENV PATH="$PATH:/root/.dotnet/tools"
RUN dotnet tool install --global dotnet-ef --version 10.0.0
RUN dotnet ef migrations bundle \
    --project apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj \
    --startup-project apps/api/src/EduQuest.Api/EduQuest.Api.csproj \
    --configuration Release \
    --self-contained \
    --target-runtime linux-x64 \
    --output /app/migrator/efbundle \
    --force

# ==============================================================================
# Stage 3a: Production API Runtime (Chiseled Non-Root UID 1654, Zero Shell)
# ==============================================================================
FROM ${DOTNET_RUNTIME_IMAGE} AS api
ARG APP_VERSION="0.1.0"
ARG GIT_SHA="unknown"

LABEL org.opencontainers.image.title="eduquest-api" \
      org.opencontainers.image.version="${APP_VERSION}" \
      org.opencontainers.image.revision="${GIT_SHA}"

WORKDIR /app
COPY --from=build --chown=1654:1654 /app/publish ./

USER 1654
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_GCServer=1

EXPOSE 8080
ENTRYPOINT ["dotnet", "EduQuest.Api.dll"]

# ==============================================================================
# Stage 3b: Production Migration Runner (Run-Once Job, Isolated Credentials)
# ==============================================================================
FROM ${DOTNET_RUNTIME_DEPS_IMAGE} AS migrator
ARG APP_VERSION="0.1.0"
ARG GIT_SHA="unknown"

LABEL org.opencontainers.image.title="eduquest-migrator" \
      org.opencontainers.image.version="${APP_VERSION}" \
      org.opencontainers.image.revision="${GIT_SHA}"

WORKDIR /migrator
COPY --from=migrator-build --chown=1654:1654 /app/migrator/efbundle ./

USER 1654
ENTRYPOINT ["./efbundle"]
