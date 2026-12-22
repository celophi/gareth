# Two images, built from the same source:
#   docker build --target server .      the game server: port 8900 for games, 8901 for the admin API
#   docker build --target dashboard .   the operator dashboard, port 5107
#
# Neither holds any of the game's files. The server reads those from a folder you mount at /data.

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG VERSION=0.0.0-dev
WORKDIR /source
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/Gareth.Api --configuration Release --output /app/server -p:UseAppHost=false -p:Version=$VERSION \
    && dotnet publish src/Gareth --configuration Release --output /app/dashboard -p:UseAppHost=false -p:Version=$VERSION

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY LICENSE THIRD-PARTY-NOTICES.md /licenses/
USER $APP_UID

FROM runtime AS dashboard
ENV ASPNETCORE_HTTP_PORTS=5107
EXPOSE 5107
COPY --from=build /app/dashboard .
ENTRYPOINT ["dotnet", "Gareth.dll"]

FROM runtime AS server
ENV ASPNETCORE_HTTP_PORTS="8900;8901" \
    Admin__Port=8901 \
    Signing__PrivateKeyPath=/data/keys/response-signing.pem \
    MasterData__Directory=/data/master \
    Cdn__Directory=/data/cdn \
    Cdn__ApkPackDirectory=/data/assetpacks
EXPOSE 8900 8901
COPY --from=build /app/server .
ENTRYPOINT ["dotnet", "Gareth.Api.dll"]
