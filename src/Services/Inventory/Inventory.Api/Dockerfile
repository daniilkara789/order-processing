FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/BuildingBlocks/Messaging.Abstractions/*.csproj src/BuildingBlocks/Messaging.Abstractions/
COPY src/BuildingBlocks/Messaging.Contracts/*.csproj src/BuildingBlocks/Messaging.Contracts/
COPY src/BuildingBlocks/Messaging/*.csproj src/BuildingBlocks/Messaging/
COPY src/BuildingBlocks/ServiceDefaults/*.csproj src/BuildingBlocks/ServiceDefaults/
COPY src/Services/Inventory/Inventory.Api/*.csproj src/Services/Inventory/Inventory.Api/
RUN dotnet restore src/Services/Inventory/Inventory.Api/Inventory.Api.csproj

COPY src/ src/
RUN dotnet publish src/Services/Inventory/Inventory.Api/Inventory.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Inventory.Api.dll"]
