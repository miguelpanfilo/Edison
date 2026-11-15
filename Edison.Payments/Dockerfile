FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY . .

RUN dotnet publish ./Edison.Payments/Edison.Payments.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

COPY --from=build /app/publish .

ENV EDISON_PAGOS_PUERTO_REST=5004
ENV TZ=America/Montevideo

EXPOSE 5004

ENTRYPOINT ["dotnet", "/app/Edison.Payments.dll"]
