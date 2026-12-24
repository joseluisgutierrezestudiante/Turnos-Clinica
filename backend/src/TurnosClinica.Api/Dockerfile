# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TurnosClinica.slnx ./
COPY backend/src/TurnosClinica.Domain/TurnosClinica.Domain.csproj backend/src/TurnosClinica.Domain/
COPY backend/src/TurnosClinica.Infrastructure/TurnosClinica.Infrastructure.csproj backend/src/TurnosClinica.Infrastructure/
COPY backend/src/TurnosClinica.Api/TurnosClinica.Api.csproj backend/src/TurnosClinica.Api/
RUN dotnet restore backend/src/TurnosClinica.Api/TurnosClinica.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/src/TurnosClinica.Api/TurnosClinica.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build --chown=app:app /app/publish .

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "TurnosClinica.Api.dll"]
