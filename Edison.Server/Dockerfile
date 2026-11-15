FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY Edison.Server/Edison.Server.csproj Edison.Server/
COPY Edison.Common/Edison.Common.csproj Edison.Common/
RUN dotnet restore Edison.Server/Edison.Server.csproj

COPY . .
RUN dotnet publish Edison.Server/Edison.Server.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

COPY --from=build /app/publish .

ENV EDISON_PUERTO=5000
ENV EDISON_CARPETA_IMAGENES=/app/imagenes
ENV EDISON_CARPETA_COMPROBANTES=/app/comprobantes
ENV EDISON_TIEMPO_CONFIRMACION_SEGUNDOS=10
ENV EDISON_CARGAR_DATOS=false
ENV TZ=America/Montevideo

EXPOSE 5000 5001 5002

ENTRYPOINT ["dotnet", "/app/Edison.Server.dll"]
