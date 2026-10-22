FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /app

COPY . .

ENV EDISON_SERVIDOR_IP=127.0.0.1
ENV EDISON_SERVIDOR_PUERTO=5000

ENTRYPOINT dotnet run --project ./Edison.Client/Edison.Client.csproj --configuration Release
