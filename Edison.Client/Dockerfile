FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /app

COPY . .

RUN dotnet publish ./Edison.Client/Edison.Client.csproj \
    --configuration Release \
    --output /app/publish

ENV EDISON_SERVIDOR_IP=127.0.0.1
ENV EDISON_SERVIDOR_PUERTO=5000
ENV EDISON_CARPETA_DESCARGAS=/app/descargas

ENTRYPOINT ["dotnet", "/app/publish/Edison.Client.dll"]
