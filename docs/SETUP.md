# EDISON — Guía de instalación y ejecución

[← Volver al README](../README.es.md)

Sistema de reservas y ventas de vehículos eléctricos en .NET 8.0. Incluye el servidor principal, los servidores de pagos, estadísticas y comprobantes, y los clientes principal (TCP), de pagos y administrativo.

---

## Requisitos

- **Docker Desktop** para levantar toda la solución con Docker Compose (ver [Docker](#docker)). Es la forma recomendada
- **ASP.NET Core Runtime 8.0** para usar los ejecutables publicados. Ese runtime incluye el .NET Runtime que usan los clientes ([descargar](https://dotnet.microsoft.com/en-us/download/dotnet/8.0))
- **MySQL 8** y **RabbitMQ 4**. Lo más simple es usar los contenedores `mysql` y `rabbitmq` de Docker Compose, también al usar los ejecutables (ver [Base de datos y RabbitMQ](#base-de-datos-y-rabbitmq))

---

## Estructura de archivos publicados

Los ejecutables se descargan de la [release v.3.0.0](../../../releases/tag/v.3.0.0): `edison-v3.0.0-windows-x64.zip` y `edison-v3.0.0-macos-arm64.zip`. Los comandos de esta guía se ejecutan desde la carpeta donde se descomprimen, que queda con esta estructura:

```
publish/
├── windows/
│   ├── Edison.Server/          ← Servidor principal para Windows (x64)
│   ├── Edison.Client/          ← Cliente principal (TCP) para Windows (x64)
│   ├── Edison.Payments/        ← Servidor de pagos para Windows (x64)
│   ├── Edison.PaymentsClient/  ← Cliente de pagos para Windows (x64)
│   ├── Edison.Statistics/      ← Servidor de estadísticas para Windows (x64)
│   ├── Edison.AdminClient/     ← Cliente administrativo para Windows (x64)
│   └── Edison.Receipts/        ← Servidor de comprobantes para Windows (x64)
└── mac/                        ← Las mismas siete aplicaciones para macOS (ARM64 / Apple Silicon)
```

Cada carpeta contiene el ejecutable y todas sus dependencias. Son portables: no hace falta instalar el proyecto, solo copiar la carpeta.

---

## Ejecutables

| Aplicación | Windows | macOS |
|---|---|---|
| Servidor principal | `Edison.Server.exe` | `Edison.Server` |
| Cliente principal (TCP) | `Edison.Client.exe` | `Edison.Client` |
| Servidor de pagos | `Edison.Payments.exe` | `Edison.Payments` |
| Cliente de pagos | `Edison.PaymentsClient.exe` | `Edison.PaymentsClient` |
| Servidor de estadísticas | `Edison.Statistics.exe` | `Edison.Statistics` |
| Cliente administrativo | `Edison.AdminClient.exe` | `Edison.AdminClient` |
| Servidor de comprobantes | `Edison.Receipts.exe` | `Edison.Receipts` |

**Siempre iniciar el servidor principal antes que los demás.** Los pasos están en [Ejecución](#ejecución).

---

## Configuración del servidor

La configuración se realiza mediante variables de entorno. Si falta una variable requerida, la clave JWT tiene menos de 32 caracteres o el servidor no puede conectarse a MySQL, el servidor muestra un mensaje de error y termina.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_PUERTO` | Puerto TCP en el que escucha el servidor | `5000` |
| `EDISON_PUERTO_REST` | Puerto HTTP de la API REST y del WebSocket | `5001` |
| `EDISON_PUERTO_GRPC` | Puerto gRPC del servidor principal | `5002` |
| `EDISON_CARPETA_IMAGENES` | Carpeta donde se almacenan las imágenes de los modelos | `Imagenes` |
| `EDISON_CARPETA_COMPROBANTES` | Carpeta donde se guardan los comprobantes de reservas confirmadas | `Comprobantes` |
| `EDISON_TIEMPO_CONFIRMACION_SEGUNDOS` | Segundos antes de confirmar o rechazar una reserva pendiente | `10` |
| `EDISON_CARGAR_DATOS` | Si es `true`, precarga datos de ejemplo al iniciar con la base vacía | `false` |
| `DB_HOST` | Host del servidor MySQL | **requerida** |
| `DB_PORT` | Puerto del servidor MySQL | `3306` |
| `DB_NAME` | Nombre de la base de datos | **requerida** |
| `DB_USER` | Usuario de la base de datos | **requerida** |
| `DB_PASSWORD` | Contraseña del usuario de la base de datos | **requerida** |
| `RABBITMQ_HOST` | Host de RabbitMQ | `localhost` |
| `RABBITMQ_PORT` | Puerto AMQP de RabbitMQ | `5672` |
| `RABBITMQ_USER` | Usuario de RabbitMQ | **requerida** |
| `RABBITMQ_PASSWORD` | Contraseña del usuario de RabbitMQ | **requerida** |
| `EDISON_CLAVE_INTERNA` | Clave compartida para autenticar las llamadas internas entre servicios | **requerida** |
| `EDISON_JWT_CLAVE` | Clave de firma de los tokens JWT, de al menos 32 caracteres | **requerida** |
| `EDISON_JWT_EMISOR` | Emisor del token (`iss`) | `edison` |
| `EDISON_JWT_DESTINATARIO` | Destinatario del token (`aud`) | `edison` |
| `EDISON_JWT_DURACION_MINUTOS` | Tiempo de validez del token en minutos | `60` |

La tabla muestra los valores por defecto del código. Docker Compose usa los valores de desarrollo de `server.env.variables`. El servidor principal y el de pagos deben usar la misma clave, emisor y destinatario JWT, y todos los servicios la misma `EDISON_CLAVE_INTERNA`.

### Archivos de configuración y credenciales

El código no contiene credenciales. Cada aplicación tiene un archivo versionado con los valores de desarrollo y admite un archivo local opcional que los sobrescribe:

| Aplicación | Archivo versionado | Archivo local opcional (`.gitignore`) |
|---|---|---|
| Servidor principal y MySQL | `server.env.variables` | `server.env` |
| Cliente principal | `client.env.variables` | `client.env` |
| Servidor de pagos | `payments.env.variables` | `payments.env` |
| Cliente de pagos | `payments-client.env.variables` | `payments-client.env` |
| Servidor de estadísticas | `statistics.env.variables` | `statistics.env` |
| Cliente administrativo | `admin.env.variables` | `admin.env` |
| Servidor de comprobantes | `receipts.env.variables` | `receipts.env` |

Con los valores de desarrollo el sistema funciona sin configuración adicional. Para cambiar un valor, crear el archivo local con las variables a sobrescribir. Si se cambia la contraseña del usuario de MySQL, `DB_PASSWORD` y `MYSQL_PASSWORD` deben coincidir. Las variables `MYSQL_*` se aplican solo al crear la base por primera vez: si ya existe, hay que recrearla con `docker compose down -v`.

Para ejecutar el servidor desde el IDE, las variables se definen en `Edison.Server/Properties/launchSettings.json`, que también está en `.gitignore`:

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
        "DB_PASSWORD": "edison_dev",
        "RABBITMQ_HOST": "localhost",
        "RABBITMQ_USER": "edison",
        "RABBITMQ_PASSWORD": "edison_dev",
        "EDISON_CLAVE_INTERNA": "edison-clave-interna-dev",
        "EDISON_JWT_CLAVE": "edison-clave-desarrollo-32bytes!!",
        "EDISON_JWT_EMISOR": "edison-principal",
        "EDISON_JWT_DESTINATARIO": "edison-servicios"
      }
    }
  }
}
```

En Rider, la configuración de ejecución debe ser de tipo **.NET Launch Settings Profile** (Run → Edit Configurations → + → .NET Launch Settings Profile, con el perfil `Edison.Server`). La configuración de tipo .NET Project no lee `launchSettings.json`.

### Tablas

El script `schema.sql` crea las tablas y los triggers. Docker Compose lo monta en `/docker-entrypoint-initdb.d/` del servicio `mysql`, y MySQL lo ejecuta automáticamente la primera vez que se crea la base (ver [Docker Compose](#docker-compose)).

Para verificar que las tablas existen:

```bash
docker compose exec mysql mysql -u edison -p edison -e "SHOW TABLES;"
```

### Aplicar migraciones

Una instalación nueva no necesita migraciones: `schema.sql` ya define el esquema actual. Las migraciones de la carpeta `migrations/` solo hacen falta para actualizar una base creada con una versión anterior, conservando sus datos.

1. Detener las aplicaciones que escriben en la base y mantener MySQL encendido.
2. Hacer un respaldo de la base, por ejemplo con **Server → Data Export** en MySQL Workbench.
3. Ejecutar en orden numérico cada script pendiente, completo. Si aparece un error, detenerse y revisar la base antes de seguir.
4. Iniciar las aplicaciones actualizadas.

También se puede ejecutar cada archivo desde el cliente de consola de MySQL:

```text
mysql -h <host> -P <puerto> -u <usuario> -p <nombre-base>
mysql> SOURCE /ruta/al/proyecto/migrations/<archivo>.sql;
```

En Windows, usar `/` en la ruta del archivo, por ejemplo `C:/Git/proyecto/migrations/<archivo>.sql`.

Si se pueden descartar los datos, es más simple recrear la base con `docker compose down -v`.

### Conexión desde MySQL Workbench

1. En la pantalla de inicio, presionar **+** junto a "MySQL Connections".
2. Completar:

   | Campo | Valor |
   |---|---|
   | Connection Name | `Edison Docker` |
   | Hostname | `127.0.0.1` |
   | Port | `3307` |
   | Username | valor de `DB_USER` |
   | Password | **Store in Vault…** → valor de `DB_PASSWORD` |
   | Default Schema | valor de `DB_NAME` |

3. Presionar **Test Connection**. Debe indicar "Successfully made the MySQL connection".

El puerto es `3307` (el del contenedor). Si en la máquina hay un MySQL instalado localmente, ese usa el `3306` y es un servidor distinto.

### Datos de prueba precargados

Si existe algún registro en `Usuarios`, `Vehiculos`, `Reservas` o `Historial`, se omite toda la carga. No se completan datos de prueba faltantes de una carga parcial.

Cuando `EDISON_CARGAR_DATOS=true` y la base está vacía, el servidor inicia con:

**Usuarios** (contraseña `demo1234` para todos):
- `demo1`, `demo2`, `demo3`

**Vehículos:**
- BYD Dolphin — $28.000 — Stock: 4
- Tesla Model 3 — $42.000 — Stock: 3
- Renault Kwid E-Tech — $23.000 — Stock: 2

**Reservas** (se confirman solas a los `EDISON_TIEMPO_CONFIRMACION_SEGUNDOS`):
- `demo1`: Tesla Model 3, Renault Kwid E-Tech y BYD Dolphin
- `demo2`: Tesla Model 3
- `demo3`: ninguna

Son las reservas que usan los escenarios de la colección Postman (ver [`postman/README.md`](../postman/README.md)).

---

## Configuración del cliente

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_SERVIDOR_IP` | Dirección IP del servidor al que conectarse | `127.0.0.1` |
| `EDISON_SERVIDOR_PUERTO` | Puerto del servidor | `5000` |
| `EDISON_CARPETA_DESCARGAS` | Carpeta por defecto para las imágenes descargadas | Carpeta desde la que se ejecuta el cliente |

Si el servidor corre en otra máquina, definir `EDISON_SERVIDOR_IP` con la IP correspondiente.

---

## Ejecución

Para ejecutar las aplicaciones con Docker, ver [Docker](#docker). Esta sección explica cómo usar los ejecutables de `publish/`.

### Base de datos y RabbitMQ

El servidor necesita MySQL y RabbitMQ. Para levantar solo esos dos con Docker, desde la raíz de la solución:

```bash
docker compose up -d --wait mysql rabbitmq
```

La base queda disponible en `127.0.0.1:3307` y RabbitMQ en `127.0.0.1:5672`, con las credenciales de desarrollo de `server.env.variables`. La primera vez se crean las tablas y los triggers con `schema.sql`.

Si los demás servicios de Compose están en ejecución, detenerlos antes con `docker compose stop server payments statistics receipts`, porque usan los mismos puertos y las mismas colas que los ejecutables.

### Windows

Cada aplicación se abre en su propia terminal de PowerShell, dentro de su carpeta de `publish/windows`, en este orden:

1. Servidor principal, en `publish/windows/Edison.Server/`:
   ```powershell
   $env:DB_HOST="127.0.0.1"; $env:DB_PORT="3307"; $env:DB_NAME="edison"; $env:DB_USER="edison"; $env:DB_PASSWORD="edison_dev"
   $env:RABBITMQ_USER="edison"; $env:RABBITMQ_PASSWORD="edison_dev"
   $env:EDISON_CLAVE_INTERNA = "edison-clave-interna-dev"
   $env:EDISON_JWT_CLAVE = "edison-clave-desarrollo-32bytes!!"
   $env:EDISON_JWT_EMISOR = "edison-principal"
   $env:EDISON_JWT_DESTINATARIO = "edison-servicios"
   .\Edison.Server.exe
   ```
   Para cargar los datos de prueba sobre una base vacía, agregar `$env:EDISON_CARGAR_DATOS="true"` antes de ejecutarlo.
2. Servidor de pagos, en `publish/windows/Edison.Payments/`:
   ```powershell
   $env:DB_HOST="127.0.0.1"; $env:DB_PORT="3307"; $env:DB_NAME="edison"; $env:DB_USER="edison"; $env:DB_PASSWORD="edison_dev"
   $env:EDISON_JWT_CLAVE = "edison-clave-desarrollo-32bytes!!"
   $env:EDISON_JWT_EMISOR = "edison-principal"
   $env:EDISON_JWT_DESTINATARIO = "edison-servicios"
   $env:EDISON_CLAVE_INTERNA = "edison-clave-interna-dev"
   $env:EDISON_PRINCIPAL_GRPC = "http://localhost:5002"
   $env:EDISON_WEBHOOK_URL = "http://localhost:5001/webhook/acreditacion"
   .\Edison.Payments.exe
   ```
3. Servidor de estadísticas, en `publish/windows/Edison.Statistics/`:
   ```powershell
   $env:RABBITMQ_USER="edison"; $env:RABBITMQ_PASSWORD="edison_dev"
   $env:EDISON_CLAVE_INTERNA = "edison-clave-interna-dev"
   .\Edison.Statistics.exe
   ```
   El estado se guarda en `Estadisticas\estadisticas.json`, dentro de la carpeta del ejecutable.
4. Servidor de comprobantes, en `publish/windows/Edison.Receipts/`:
   ```powershell
   $env:RABBITMQ_USER="edison"; $env:RABBITMQ_PASSWORD="edison_dev"
   .\Edison.Receipts.exe
   ```
   Los comprobantes se escriben en `Comprobantes\Ventas`, dentro de la carpeta del ejecutable. Para notificar a una plataforma externa, agregar `$env:EDISON_COMPROBANTE_WEBHOOK_URL` con la URL del webhook.
5. Clientes, cada uno en su carpeta. Por defecto se conectan a `localhost`, así que no necesitan variables:
   ```powershell
   .\Edison.Client.exe          # en publish/windows/Edison.Client/
   .\Edison.PaymentsClient.exe  # en publish/windows/Edison.PaymentsClient/
   .\Edison.AdminClient.exe     # en publish/windows/Edison.AdminClient/
   ```

### macOS

Los pasos son los mismos que en Windows, cada aplicación en su propia terminal y dentro de su carpeta de `publish/mac`. Se ejecutan con `dotnet <aplicación>.dll`, que funciona aunque macOS bloquee el ejecutable nativo por no estar firmado.

1. Servidor principal, en `publish/mac/Edison.Server/`:
   ```bash
   DB_HOST=127.0.0.1 DB_PORT=3307 DB_NAME=edison DB_USER=edison DB_PASSWORD=edison_dev \
   RABBITMQ_USER=edison RABBITMQ_PASSWORD=edison_dev \
   EDISON_CLAVE_INTERNA='edison-clave-interna-dev' \
   EDISON_JWT_CLAVE='edison-clave-desarrollo-32bytes!!' \
   EDISON_JWT_EMISOR=edison-principal EDISON_JWT_DESTINATARIO=edison-servicios \
   dotnet Edison.Server.dll
   ```
2. Servidor de pagos, en `publish/mac/Edison.Payments/`:
   ```bash
   DB_HOST=127.0.0.1 DB_PORT=3307 DB_NAME=edison DB_USER=edison DB_PASSWORD=edison_dev \
   EDISON_JWT_CLAVE='edison-clave-desarrollo-32bytes!!' \
   EDISON_JWT_EMISOR=edison-principal EDISON_JWT_DESTINATARIO=edison-servicios \
   EDISON_CLAVE_INTERNA='edison-clave-interna-dev' \
   EDISON_PRINCIPAL_GRPC=http://localhost:5002 \
   EDISON_WEBHOOK_URL=http://localhost:5001/webhook/acreditacion \
   dotnet Edison.Payments.dll
   ```
3. Servidor de estadísticas, en `publish/mac/Edison.Statistics/`:
   ```bash
   RABBITMQ_USER=edison RABBITMQ_PASSWORD=edison_dev \
   EDISON_CLAVE_INTERNA='edison-clave-interna-dev' \
   dotnet Edison.Statistics.dll
   ```
4. Servidor de comprobantes, en `publish/mac/Edison.Receipts/`:
   ```bash
   RABBITMQ_USER=edison RABBITMQ_PASSWORD=edison_dev \
   dotnet Edison.Receipts.dll
   ```
5. Clientes, cada uno en su carpeta:
   ```bash
   dotnet Edison.Client.dll          # en publish/mac/Edison.Client/
   dotnet Edison.PaymentsClient.dll  # en publish/mac/Edison.PaymentsClient/
   dotnet Edison.AdminClient.dll     # en publish/mac/Edison.AdminClient/
   ```

El resto de las variables son opcionales y usan los valores por defecto. Las carpetas de imágenes y comprobantes se crean en la carpeta desde la que se ejecuta cada servidor.

### Cerrar el servidor

Escribir `salir` en la consola del servidor y presionar Enter. El servidor cerrará todas las conexiones activas antes de terminar.

Con Docker, el comando se escribe en la consola abierta con `docker attach edison-server` (ver [Docker Compose](#docker-compose)).

### Comprobantes de reservas

Al confirmarse una reserva se escribe `comprobante-{idReserva}.txt`, con el identificador, usuario, modelo y fecha de confirmación, en `EDISON_CARPETA_COMPROBANTES`. Cancelar una reserva pendiente interrumpe su temporizador y no genera comprobante. Cancelar una reserva que ya fue confirmada conserva el comprobante de esa confirmación.

**Limitación conocida:** al reiniciar el servidor, las reservas pendientes permanecen en MySQL, pero no se vuelve a programar su procesamiento. No se confirman ni rechazan automáticamente y mantienen la unidad ocupada hasta que el usuario las cancela.

---

## Docker

### Requisitos

- Docker Desktop instalado y en ejecución

### Docker Compose

El archivo `docker-compose.yml` define todos los servicios de la solución. Las imágenes se compilan a partir del código fuente. La carpeta `publish/` no se utiliza en Docker. Desde la raíz de la solución:

1. Compilar las imágenes:
   ```bash
   docker compose build
   ```
2. Levantar los servidores. Compose arranca antes MySQL y RabbitMQ y espera a que estén listos:
   ```bash
   docker compose up -d server payments statistics receipts
   ```
3. Comprobar que todo esté en ejecución:
   ```bash
   docker compose ps
   ```
   Tienen que aparecer `server`, `payments`, `statistics`, `receipts`, `mysql` y `rabbitmq`, con `mysql` y `rabbitmq` en estado healthy. Si alguno no arranca, su salida se consulta con `docker compose logs <servicio>`, por ejemplo `docker compose logs server`.
4. Abrir los clientes, cada uno en su propia terminal:
   ```bash
   docker compose run --rm client            # cliente principal (TCP)
   docker compose run --rm payments-client   # cliente de pagos
   docker compose run --rm admin             # cliente administrativo
   ```
   Se pueden abrir varios clientes del mismo tipo ejecutando el comando en distintas terminales. `--rm` borra el contenedor al salir.

Para usar la consola del servidor principal (por ejemplo, para cerrarlo con `salir`):

```bash
docker attach edison-server
```

Para dejar la consola sin detener el servidor, presionar Ctrl+P y luego Ctrl+Q.

La interfaz de RabbitMQ queda en http://localhost:15672 (usuario `edison`, contraseña `edison_dev`). En la pestaña **Queues and Streams** se ven las cuatro colas de eventos y sus colas de errores `.dlq`.

Para detener todo conservando los datos:

```bash
docker compose down
```

Para borrar también los datos de la base, los mensajes pendientes de RabbitMQ y el estado de estadísticas:

```bash
docker compose down -v
```

| Servicio | Variables | Puerto en el host | Dirección dentro de Compose |
|---|---|---|---|
| `mysql` | `server.env.variables` (+ `server.env`) | `3307` | `mysql:3306` |
| `rabbitmq` | — | `5672`, `15672` | `rabbitmq:5672` |
| `server` | `server.env.variables` (+ `server.env`) | `5000` (TCP), `5001` (REST y WebSocket), `5002` (gRPC) | `server:5000`, `server:5001`, `server:5002` |
| `payments` | `payments.env.variables` (+ `payments.env`) | `5004` (REST) | `payments:5004` |
| `statistics` | `statistics.env.variables` (+ `statistics.env`) | `5003` (gRPC) | `statistics:5003` |
| `receipts` | `receipts.env.variables` (+ `receipts.env`) | — | — |
| `client` | `client.env.variables` (+ `client.env`) | — | — |
| `payments-client` | `payments-client.env.variables` (+ `payments-client.env`) | — | — |
| `admin` | `admin.env.variables` (+ `admin.env`) | — | — |

Los clientes ejecutados con `docker compose run` usan las direcciones internas. Postman y los ejecutables, que corren fuera de Docker, usan los puertos del host.

### Configuración local y datos de prueba

Los archivos locales (`server.env`, `payments.env`, etc.) redefinen valores sin modificar los archivos versionados (ver [Archivos de configuración y credenciales](#archivos-de-configuración-y-credenciales)).

Por ejemplo, para iniciar el servidor con datos de prueba, crear `server.env` antes de levantar la solución por primera vez:

```
EDISON_CARGAR_DATOS=true
```

Los cambios de un servidor se aplican al recrear su contenedor, por ejemplo:

```bash
docker compose up -d --force-recreate server
```

Los cambios de los clientes se aplican en el próximo `docker compose run`.

### Varias instancias del servidor de comprobantes

Todas las instancias de `receipts` consumen la misma cola (`comprobantes.ventas`) y RabbitMQ entrega cada venta a una sola. Con la solución en ejecución:

```bash
docker compose up -d --scale receipts=2 receipts
docker compose ps receipts
docker compose logs -f receipts
```

Cada línea del log empieza con el identificador de la instancia. Para que el reparto se note, crear `receipts.env` con una demora y volver a ejecutar el comando de escalado:

```
EDISON_DEMORA_COMPROBANTE_SEGUNDOS=3
```

Para volver a una sola instancia:

```bash
docker compose up -d --scale receipts=1 receipts
```

### Acceso a los archivos desde el host

Los servidores y el cliente principal guardan sus archivos en carpetas del host montadas en `docker-compose.yml`. Todas están en `.gitignore` y Docker las crea si no existen.

| Carpeta en el host | Servicio | Contenido |
|---|---|---|
| `./Imagenes` | `server` | Imágenes de los modelos |
| `./Comprobantes` | `server` | Comprobantes de reservas confirmadas |
| `./Comprobantes/Ventas` | `receipts` | Comprobantes de venta (`venta-{saleId}.txt`) |
| `./imgs` (solo lectura) | `client` | Imágenes para subir al dar de alta o modificar un modelo |
| `./Descargas` | `client` | Imágenes descargadas desde el cliente |

Para subir una imagen desde el cliente principal, copiarla a `./imgs` e ingresar la ruta `/app/imgs/nombre.jpg`. Para descargar, cuando el cliente pida la carpeta de destino, presionar Enter: la imagen se guarda en `./Descargas`.

El estado del servidor de estadísticas no está en una carpeta del host sino en el volumen `statistics-data`, igual que los datos de MySQL (`mysql-data`) y RabbitMQ (`rabbitmq-data`).

### Colección de Postman

La colección y el entorno **Edison - local** están en `postman/`. Los pasos para usarla están en [`postman/README.md`](../postman/README.md) y la prueba del WebSocket en [`postman/websocket.md`](../postman/websocket.md).

### Construir las imágenes por separado

```bash
docker build -t edison-server -f Edison.Server/Dockerfile .
docker build -t edison-client -f Edison.Client/Dockerfile .
docker build -t edison-payments -f Edison.Payments/Dockerfile .
docker build -t edison-payments-client -f Edison.PaymentsClient/Dockerfile .
docker build -t edison-statistics -f Edison.Statistics/Dockerfile .
docker build -t edison-admin -f Edison.AdminClient/Dockerfile .
docker build -t edison-receipts -f Edison.Receipts/Dockerfile .
```

Todas usan la raíz de la solución como contexto, para incluir los proyectos compartidos y los `.proto` de `protos/`.
