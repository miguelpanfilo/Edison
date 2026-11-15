FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY . .

RUN dotnet publish ./Edison.Statistics/Edison.Statistics.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

COPY --from=build /app/publish .

ENV EDISON_ESTADISTICAS_ARCHIVO=/app/datos/estadisticas.json
ENV EDISON_ESTADISTICAS_PUERTO_GRPC=5003
ENV TZ=America/Montevideo

EXPOSE 5003

ENTRYPOINT ["dotnet", "/app/Edison.Statistics.dll"]
