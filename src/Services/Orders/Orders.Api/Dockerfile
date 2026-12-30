FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/BuildingBlocks/Messaging.Abstractions/*.csproj src/BuildingBlocks/Messaging.Abstractions/
COPY src/BuildingBlocks/Messaging.Contracts/*.csproj src/BuildingBlocks/Messaging.Contracts/
COPY src/BuildingBlocks/Messaging/*.csproj src/BuildingBlocks/Messaging/
COPY src/BuildingBlocks/ServiceDefaults/*.csproj src/BuildingBlocks/ServiceDefaults/
COPY src/Services/Orders/Orders.Domain/*.csproj src/Services/Orders/Orders.Domain/
COPY src/Services/Orders/Orders.Application/*.csproj src/Services/Orders/Orders.Application/
COPY src/Services/Orders/Orders.Infrastructure/*.csproj src/Services/Orders/Orders.Infrastructure/
COPY src/Services/Orders/Orders.Api/*.csproj src/Services/Orders/Orders.Api/
RUN dotnet restore src/Services/Orders/Orders.Api/Orders.Api.csproj

COPY src/ src/
RUN dotnet publish src/Services/Orders/Orders.Api/Orders.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Orders.Api.dll"]
