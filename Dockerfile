# GeoAssets — one container: the API (and, from T-03, the built SPA). ADR-001, ADR-011.
# Multi-stage: build the SPA with Node, build the API with the SDK, run on the ASP.NET Core runtime as a non-root
# user, HTTPS only on 8443.

# The SPA (web/), built into the API's wwwroot (task-specs T-03 Q1, D-48). The string/token/API-type checks
# run in CI (web job); here only the type check and the bundle.
FROM node:22-bookworm-slim AS web
WORKDIR /src/web
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npm run build:app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/GeoAssets.Api/GeoAssets.Api.csproj src/GeoAssets.Api/
RUN dotnet restore src/GeoAssets.Api/GeoAssets.Api.csproj
COPY src/GeoAssets.Api/ src/GeoAssets.Api/
# Boundary files embedded into the assembly (ADR-008 v3.1, task-specs T-02 Q5).
COPY data/boundary/ksa-boundary.geojson data/boundary/boundary-source.json data/boundary/check-result.json* data/boundary/
COPY --from=web /src/src/GeoAssets.Api/wwwroot/ src/GeoAssets.Api/wwwroot/
RUN dotnet publish src/GeoAssets.Api/GeoAssets.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
# Photo volume mount point, owned by the non-root app user so a new named volume is writable.
RUN mkdir -p /data/photos && chown "$APP_UID" /data/photos
COPY --from=build /app .
USER $APP_UID
# HTTPS only: no plain HTTP listener (ADR-007 RV-SEC-02). The certificate comes from Kestrel__Certificates__Default__*.
ENV ASPNETCORE_HTTP_PORTS= \
    ASPNETCORE_HTTPS_PORTS=8443
EXPOSE 8443
ENTRYPOINT ["dotnet", "GeoAssets.Api.dll"]
