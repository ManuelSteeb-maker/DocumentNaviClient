FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

USER root
COPY certs/redis-ca.crt /usr/local/share/ca-certificates/redis-ca.crt
RUN update-ca-certificates

USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# WICHTIG:
# Wir kopieren ALLES, inklusive obj/ und bin/, die bereits im CI erzeugt wurden
COPY . .

# KEIN Restore im Container – MudBlazor wäre nicht erreichbar
RUN dotnet build "DocumentNavi.csproj" -c $BUILD_CONFIGURATION --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "DocumentNavi.csproj" -c $BUILD_CONFIGURATION --no-build -o /app/publish /p:UseAppHost=false

FROM base AS published
WORKDIR /app
COPY . .
ENTRYPOINT ["dotnet", "DocumentNavi.dll"]

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DocumentNavi.dll"]
