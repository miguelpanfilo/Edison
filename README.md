# EDISON — Sistema de Reservas de Vehículos Eléctricos

Aplicación cliente-servidor TCP en .NET 8.0 para gestión de modelos de vehículos eléctricos y reservas.

---

## Requisitos

- **.NET 8.0 Runtime** instalado en la máquina ([descargar](https://dotnet.microsoft.com/en-us/download/dotnet/8.0))
- Conexión de red entre el equipo servidor y los clientes (puede ser la misma máquina con `127.0.0.1`)

---

## Estructura de archivos publicados

```
publish/
├── windows/
│   ├── Edison.Server/      ← Servidor para Windows (x64)
│   └── Edison.Client/      ← Cliente para Windows (x64)
└── mac/
    ├── Edison.Server/      ← Servidor para macOS (ARM64 / Apple Silicon)
    └── Edison.Client/      ← Cliente para macOS (ARM64 / Apple Silicon)
```

Cada carpeta contiene el ejecutable y todas sus dependencias. Son portables: no hace falta instalar el proyecto, solo copiar la carpeta.

---

## Ejecutables

| Plataforma | Servidor | Cliente |
|---|---|---|
| Windows | `Edison.Server.exe` | `Edison.Client.exe` |
| macOS | `Edison.Server` | `Edison.Client` |

**Siempre iniciar el servidor antes que el cliente.**

En macOS, la primera vez puede ser necesario dar permiso de ejecución:
```bash
chmod +x Edison.Server
chmod +x Edison.Client
```

---

## Configuración del servidor

La configuración se realiza mediante variables de entorno. Si alguna variable requerida no está definida, el servidor muestra un mensaje de error y termina.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_PUERTO` | Puerto TCP en el que escucha el servidor | `5000` |
| `EDISON_CARPETA_IMAGENES` | Carpeta donde se almacenan las imágenes de los modelos | `Imagenes` |
| `EDISON_TIEMPO_CONFIRMACION_SEGUNDOS` | Segundos antes de confirmar o rechazar una reserva pendiente | `10` |
| `EDISON_CARGAR_DATOS` | Si es `true`, precarga usuarios y vehículos de ejemplo al iniciar | `false` |
| `DB_HOST` | Host del servidor MySQL | **requerida** |
| `DB_PORT` | Puerto del servidor MySQL | `3306` |
| `DB_NAME` | Nombre de la base de datos | **requerida** |
| `DB_USER` | Usuario de la base de datos | **requerida** |
| `DB_PASSWORD` | Contraseña del usuario de la base de datos | **requerida** |

### Credenciales de la base de datos

Las credenciales no se versionan. El repositorio incluye `.env.example` con las variables necesarias:

1. Copiar `.env.example` como `.env` en la raíz de la solución.
2. Completar `DB_PASSWORD` y `MYSQL_ROOT_PASSWORD`.

El archivo `.env` está en `.gitignore`.

Para ejecutar el servidor desde el IDE, las variables `DB_*` se definen en `Edison.Server/Properties/launchSettings.json`, que también está en `.gitignore`:

```json
{
  "profiles": {
    "Edison.Server": {
      "commandName": "Project",
      "environmentVariables": {
        "DB_HOST": "localhost",
        "DB_PORT": "3307",
        "DB_NAME": "edison",
        "DB_USER": "edison",
        "DB_PASSWORD": "<contraseña>"
      }
    }
  }
}
```

### Tablas

El script `schema.sql` crea las tablas. Con Docker se ejecuta automáticamente al crear el contenedor de MySQL. Para ejecutarlo a mano sobre una base existente:

```bash
mysql -u <usuario> -p <nombre-base> < schema.sql
```

### Datos de prueba precargados

Cuando `EDISON_CARGAR_DATOS=true`, el servidor inicia con:

**Usuarios** (contraseña `demo1234` para todos):
- `demo1`, `demo2`, `demo3`

**Vehículos:**
- BYD Dolphin — $28.000 — Stock: 4
- Tesla Model 3 — $42.000 — Stock: 3
- Renault Kwid E-Tech — $23.000 — Stock: 2

---

## Configuración del cliente

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_SERVIDOR_IP` | Dirección IP del servidor al que conectarse | `127.0.0.1` |
| `EDISON_SERVIDOR_PUERTO` | Puerto del servidor | `5000` |

Si el servidor corre en otra máquina, definir `EDISON_SERVIDOR_IP` con la IP correspondiente.

---

## Ejecución

### Windows

1. Abrir una terminal en `publish/windows/Edison.Server/` y ejecutar:
   ```
   Edison.Server.exe
   ```
2. Abrir otra terminal en `publish/windows/Edison.Client/` y ejecutar:
   ```
   Edison.Client.exe
   ```

### macOS

1. Abrir una terminal en `publish/mac/Edison.Server/` y ejecutar:
   ```
   ./Edison.Server
   ```
2. Abrir otra terminal en `publish/mac/Edison.Client/` y ejecutar:
   ```
   ./Edison.Client
   ```

### Cerrar el servidor

Escribir `salir` en la consola del servidor y presionar Enter. El servidor cerrará todas las conexiones activas antes de terminar.

---

## Docker

### Requisitos

- Docker instalado ([descargar](https://www.docker.com/products/docker-desktop))

### Construir la imagen del servidor

Desde la raíz de la solución:

```bash
docker build -t edison-server -f Edison.Server/Dockerfile .
```

### Correr el servidor

```bash
docker run \
  -e EDISON_PUERTO=5000 \
  -e DB_HOST=<host> \
  -e DB_PORT=3306 \
  -e DB_NAME=edison \
  -e DB_USER=<usuario> \
  -e DB_PASSWORD=<contraseña> \
  -e EDISON_CARPETA_IMAGENES=/app/imagenes \
  -v /ruta/host/imagenes:/app/imagenes \
  -p 5000:5000 \
  edison-server
```

El volumen `-v /ruta/host/imagenes:/app/imagenes` permite que las imágenes escritas dentro del contenedor sean accesibles desde la máquina host. Reemplazar `/ruta/host/imagenes` por la carpeta local deseada.

En PowerShell se puede usar `${PWD}` para la ruta actual:

```powershell
docker run -e EDISON_PUERTO=5000 -e DB_HOST=<host> -e DB_NAME=edison -e DB_USER=<usuario> -e DB_PASSWORD=<contraseña> -e EDISON_CARPETA_IMAGENES=/app/imagenes -v "${PWD}/imagenes:/app/imagenes" -p 5000:5000 edison-server
```