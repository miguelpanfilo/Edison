FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY . .

RUN dotnet publish ./Edison.AdminClient/Edison.AdminClient.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0

WORKDIR /app

COPY --from=build /app/publish .

ENV TZ=America/Montevideo

ENTRYPOINT ["dotnet", "/app/Edison.AdminClient.dll"]
