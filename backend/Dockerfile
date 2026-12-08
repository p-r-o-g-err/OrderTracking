FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/src/OrderTracking.Domain/OrderTracking.Domain.csproj backend/src/OrderTracking.Domain/
COPY backend/src/OrderTracking.Application/OrderTracking.Application.csproj backend/src/OrderTracking.Application/
COPY backend/src/OrderTracking.Infrastructure/OrderTracking.Infrastructure.csproj backend/src/OrderTracking.Infrastructure/
COPY backend/src/OrderTracking.Api/OrderTracking.Api.csproj backend/src/OrderTracking.Api/

RUN dotnet restore backend/src/OrderTracking.Api/OrderTracking.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/src/OrderTracking.Api/OrderTracking.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "OrderTracking.Api.dll"]
