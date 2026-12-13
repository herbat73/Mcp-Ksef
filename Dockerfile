FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build

# Add Cirf NuGet server here (no credentials: they are passed as a BuildKit secret to the publish step only)
RUN dotnet nuget add source "https://nuget.pkg.github.com/CIRFMF/index.json" --name cirf

COPY ./Shared /source/Shared
COPY ./Mcp-Ksef.HybridApp /source/Mcp-Ksef.HybridApp

WORKDIR /source/Mcp-Ksef.HybridApp

ARG TARGETARCH
# NuGet reads the credential from NuGetPackageSourceCredentials_<source name>, so it is never written to the image.
RUN --mount=type=secret,id=nuget_token,required=true \
    export NuGetPackageSourceCredentials_cirf="Username=token;Password=$(cat /run/secrets/nuget_token)" && \
    case "$TARGETARCH" in \
      "amd64") RID="linux-musl-x64" ;; \
      "arm64") RID="linux-musl-arm64" ;; \
      *) RID="linux-musl-x64" ;; \
    esac && \
    dotnet publish -c Release -o /app -r $RID --self-contained false

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS final

ARG APP_VERSION

RUN echo "Setting image version: $APP_VERSION"

LABEL version="${APP_VERSION}"
LABEL release="mcp-ksef"
LABEL org.opencontainers.image.version="${APP_VERSION}"
LABEL org.opencontainers.image.title="mcp-ksef"
LABEL org.opencontainers.image.description="Serwer MCP dla KSeF"
LABEL org.opencontainers.image.url="https://github.com/herbat73/Mcp-Ksef"
LABEL org.opencontainers.image.source="https://github.com/herbat73/Mcp-Ksef"
LABEL org.opencontainers.image.licenses="MIT"

WORKDIR /app

COPY --from=build /app .

USER $APP_UID

ENTRYPOINT ["dotnet", "Mcp-Ksef.HybridApp.dll"]
