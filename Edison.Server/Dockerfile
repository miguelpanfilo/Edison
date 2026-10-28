FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /app

COPY . .

RUN dotnet publish ./Edison.Server/Edison.Server.csproj \
    --configuration Release \
    --output /app/publish

ENV EDISON_PUERTO=5000
ENV EDISON_CARPETA_IMAGENES=/app/imagenes
ENV EDISON_CARPETA_COMPROBANTES=/app/comprobantes
ENV EDISON_TIEMPO_CONFIRMACION_SEGUNDOS=10
ENV EDISON_CARGAR_DATOS=false
ENV TZ=America/Montevideo

EXPOSE 5000

ENTRYPOINT ["dotnet", "/app/publish/Edison.Server.dll"]
