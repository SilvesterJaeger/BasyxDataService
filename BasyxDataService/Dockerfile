# --- Runtime base ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
# USER $APP_UID               # nur verwenden, wenn APP_UID gesetzt ist
WORKDIR /app
EXPOSE 8080
EXPOSE 8081
EXPOSE 7186

# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["BasyxDataService.csproj", "./"]
RUN dotnet restore "./BasyxDataService.csproj"

# restlichen Code kopieren und bauen
COPY . .
RUN dotnet build "./BasyxDataService.csproj" -c $BUILD_CONFIGURATION -o /app/build

# --- Publish stage ---
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./BasyxDataService.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# --- Final image ---
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "BasyxDataService.dll"]
