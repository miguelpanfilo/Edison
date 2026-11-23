# EDISON — Sistema de Reservas de Vehículos Eléctricos

Aplicación cliente-servidor TCP en .NET 8.0 para gestión de modelos de vehículos eléctricos y reservas.

---

## Requisitos

- **SDK de .NET 8.0** para ejecutar desde el código fuente, o **ASP.NET Core Runtime 8.0** para usar los ejecutables publicados. Ese runtime incluye el .NET Runtime que usan los clientes ([descargar](https://dotnet.microsoft.com/en-us/download/dotnet/8.0))
- Conexión de red entre el equipo servidor y los clientes (puede ser la misma máquina con `127.0.0.1`)
- **MySQL 8** para el servidor. Lo más simple es usar el contenedor `mysql` de Docker Compose (ver [Base de datos y RabbitMQ](#base-de-datos-y-rabbitmq))
- **RabbitMQ 4** para publicar los eventos del servidor. Lo más simple es usar el contenedor `rabbitmq` de Docker Compose (ver [RabbitMQ](#rabbitmq))

---

## Estructura de archivos publicados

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
    ├── Edison.Server/
    ├── Edison.Client/
    ├── Edison.Payments/
    ├── Edison.PaymentsClient/
    ├── Edison.Statistics/
    ├── Edison.AdminClient/
    └── Edison.Receipts/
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

**Siempre iniciar el servidor principal antes que los demás.** Los pasos para ejecutarlos están en [Ejecución](#ejecución), para [Windows](#windows) y para [macOS](#macos).

---

## Configuración del servidor

La configuración se realiza mediante variables de entorno. Si falta una variable requerida, la clave JWT tiene menos de 32 caracteres o el servidor no puede conectarse a MySQL, el servidor muestra un mensaje de error y termina.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_PUERTO` | Puerto TCP en el que escucha el servidor | `5000` |
| `EDISON_PUERTO_REST` | Puerto HTTP de la API REST | `5001` |
| `EDISON_PUERTO_GRPC` | Puerto gRPC del servidor de pagos | `5002` |
| `EDISON_CARPETA_IMAGENES` | Carpeta donde se almacenan las imágenes de los modelos | `Imagenes` |
| `EDISON_CARPETA_COMPROBANTES` | Carpeta donde se guardan los comprobantes de reservas confirmadas | `Comprobantes` |
| `EDISON_TIEMPO_CONFIRMACION_SEGUNDOS` | Segundos antes de confirmar o rechazar una reserva pendiente | `10` |
| `EDISON_CARGAR_DATOS` | Si es `true`, precarga usuarios y vehículos de ejemplo al iniciar con la base vacía | `false` |
| `DB_HOST` | Host del servidor MySQL | **requerida** |
| `DB_PORT` | Puerto del servidor MySQL | `3306` |
| `DB_NAME` | Nombre de la base de datos | **requerida** |
| `DB_USER` | Usuario de la base de datos | **requerida** |
| `DB_PASSWORD` | Contraseña del usuario de la base de datos | **requerida** |
| `RABBITMQ_HOST` | Host de RabbitMQ | `localhost` |
| `RABBITMQ_PORT` | Puerto AMQP de RabbitMQ | `5672` |
| `RABBITMQ_USER` | Usuario de RabbitMQ | **requerida** |
| `RABBITMQ_PASSWORD` | Contraseña del usuario de RabbitMQ | **requerida** |
| `EDISON_CLAVE_INTERNA` | Clave compartida con el servicio de pagos para autenticar llamadas gRPC internas | **requerida** |
| `EDISON_JWT_CLAVE` | Clave de firma de los tokens JWT, de al menos 32 caracteres | **requerida** |
| `EDISON_JWT_EMISOR` | Emisor del token (`iss`) | `edison` |
| `EDISON_JWT_DESTINATARIO` | Destinatario del token (`aud`) | `edison` |
| `EDISON_JWT_DURACION_MINUTOS` | Tiempo de validez del token en minutos | `60` |

La tabla muestra los valores por defecto del código. Docker Compose usa los valores de desarrollo de `server.env.variables`, que define `edison-principal` como emisor y `edison-servicios` como destinatario. El servidor principal y el servicio de pagos deben usar la misma clave, emisor y destinatario.

El servicio de pagos autentica sus llamadas gRPC enviando la clave de `EDISON_CLAVE_INTERNA` en el header `x-internal-key`. Ambos servicios deben tener configurado el mismo valor.

Si RabbitMQ deja de estar disponible mientras el servidor está en ejecución, el servidor sigue atendiendo clientes. Los eventos quedan pendientes en la base y se publican cuando RabbitMQ vuelve a estar disponible (ver [Publicación de eventos](#publicación-de-eventos)).

### Archivos de configuración y credenciales

El código no contiene credenciales. Docker Compose carga los valores de desarrollo desde los archivos versionados y permite sobrescribirlos con archivos locales.

| Archivo | Versionado | Contenido |
|---|---|---|
| `server.env.variables` | Sí | Variables del servidor, JWT, RabbitMQ y MySQL, con valores de desarrollo |
| `client.env.variables` | Sí | Variables del cliente |
| `server.env` | No (`.gitignore`) | Opcional: sobrescribe valores de `server.env.variables` |
| `client.env` | No (`.gitignore`) | Opcional: sobrescribe valores de `client.env.variables` |

Con Docker Compose, los valores de desarrollo permiten arrancar sin configuración adicional. Para cambiarlos, creá un archivo `server.env` con las variables que quieras sobrescribir. Si cambiás la contraseña del usuario de MySQL, `DB_PASSWORD` y `MYSQL_PASSWORD` deben coincidir. Las variables `MYSQL_*` se aplican al inicializar la base por primera vez. Si ya existe, cambiá las credenciales en MySQL o recreá la base de desarrollo si podés descartar sus datos.

Para ejecutar el servidor desde el IDE, definí las variables en `Edison.Server/Properties/launchSettings.json`, que está en `.gitignore`. Este ejemplo usa los mismos valores JWT que Docker Compose:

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
        "EDISON_PUERTO_REST": "5001",
        "EDISON_PUERTO_GRPC": "5002",
        "EDISON_CLAVE_INTERNA": "edison-clave-interna-dev",
        "EDISON_JWT_CLAVE": "edison-clave-desarrollo-32bytes!!",
        "EDISON_JWT_EMISOR": "edison-principal",
        "EDISON_JWT_DESTINATARIO": "edison-servicios",
        "EDISON_JWT_DURACION_MINUTOS": "60"
      }
    }
  }
}
```

En Rider, usá una configuración de tipo **.NET Launch Settings Profile** (Run → Edit Configurations → + → .NET Launch Settings Profile) y seleccioná el perfil `Edison.Server`. La configuración de tipo .NET Project no lee `launchSettings.json`.

### Tablas

El script `schema.sql` crea las tablas y los triggers. La tabla `Outbox` guarda los eventos pendientes de publicar en RabbitMQ (ver [Publicación de eventos](#publicación-de-eventos)). Docker Compose lo monta en `/docker-entrypoint-initdb.d/` del servicio `mysql`, y MySQL lo ejecuta automáticamente la primera vez que se crea la base (ver [Docker Compose](#docker-compose)). El script crea las tablas dentro de la base indicada en `MYSQL_DATABASE`.

Para actualizar una base existente, seguí el procedimiento de [migraciones](#aplicar-migraciones). Cambiar `schema.sql` o reiniciar el contenedor no actualiza las tablas de un volumen existente. Conservá el volumen para mantener sus datos.

Para verificar que las tablas existen:

```bash
docker compose exec mysql mysql -u edison -p edison -e "SHOW TABLES;"
```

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
4. Abrir la conexión. En el panel **Schemas**, dentro de la base → **Tables**, se ven `Historial`, `Reservas`, `Usuarios` y `Vehiculos`.

El puerto es `3307` (el del contenedor). Si en la máquina hay un MySQL instalado localmente, ese usa el `3306` y es un servidor distinto.

### Ejecutar el script manualmente

Para crear las tablas y los triggers manualmente en una base nueva:

```bash
mysql -u <usuario> -p <nombre-base> < schema.sql
```

### Aplicar migraciones

Las migraciones son scripts SQL de la carpeta `migrations/` que actualizan una base existente conservando sus datos. Se aplican manualmente, antes de iniciar la aplicación actualizada; no se ejecutan automáticamente al arrancar el servidor o MySQL.

1. Identificar los scripts pendientes según la versión instalada y leer sus instrucciones. Aplicarlos en orden numérico. El proyecto no registra automáticamente qué migraciones se ejecutaron: conservar un registro de los archivos aplicados a cada base.
2. Detener las aplicaciones que escriben en la base y mantener MySQL encendido.
3. Hacer un respaldo de la base, por ejemplo con **Server → Data Export** en MySQL Workbench, incluyendo estructura, datos y triggers.
4. Abrir la conexión en Workbench con un usuario con permisos para realizar los cambios del script. Seleccionar la base correspondiente a `DB_NAME` como esquema predeterminado.
5. Abrir el archivo SQL de cada migración pendiente y ejecutar el archivo completo. Si aparece un error, detener el procedimiento y revisar el estado de la base antes de continuar: una migración puede haber aplicado cambios parcialmente.
6. Verificar los cambios de estructura y datos esperados por cada migración, registrar su aplicación e iniciar las aplicaciones actualizadas.

También se puede ejecutar cada archivo desde el cliente de consola de MySQL:

```text
mysql -h <host> -P <puerto> -u <usuario> -p <nombre-base>
mysql> SOURCE /ruta/al/proyecto/migrations/<archivo>.sql;
```

En Windows, usar `/` en la ruta del archivo, por ejemplo `C:/Git/proyecto/migrations/<archivo>.sql`. La ruta debe ser accesible desde el equipo o contenedor donde se ejecuta el cliente MySQL.

Repetir una migración solo si sus instrucciones indican que admite reejecución. Para instalaciones nuevas, `schema.sql` define el esquema actual; las migraciones históricas ya incluidas en ese esquema no necesitan aplicarse.

### Datos de prueba precargados

Si existe algún registro en `Usuarios`, `Vehiculos`, `Reservas` o `Historial`, se omite
toda la carga. No se completan datos de prueba faltantes de una carga parcial.

Cuando `EDISON_CARGAR_DATOS=true` y la base está vacía, el servidor inicia con:

**Usuarios** (contraseña `demo1234` para todos):
- `demo1`, `demo2`, `demo3`

**Vehículos:**
- BYD Dolphin — $28.000 — Stock: 4
- Tesla Model 3 — $42.000 — Stock: 3
- Renault Kwid E-Tech — $23.000 — Stock: 2

**Reservas** (se piden como desde el cliente TCP y se confirman solas a los `EDISON_TIEMPO_CONFIRMACION_SEGUNDOS`):
- `demo1`: Tesla Model 3, Renault Kwid E-Tech y BYD Dolphin
- `demo2`: Tesla Model 3
- `demo3`: ninguna

Una vez confirmadas quedan disponibles 3 BYD Dolphin, 1 Tesla Model 3 y 1 Renault Kwid E-Tech. Son las reservas que usan los escenarios de la colección Postman (ver [`postman/README.md`](postman/README.md)).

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

Para ejecutar las aplicaciones con Docker, ver [Docker](#docker). Estos pasos usan los ejecutables de `publish/windows` o de `publish/mac`.

### Base de datos y RabbitMQ

El servidor necesita MySQL y termina con un error si no puede conectarse. También publica eventos en RabbitMQ. Para levantar ambos con Docker, desde la raíz de la solución:

```bash
docker compose up -d --wait mysql rabbitmq
```

La base queda disponible en `127.0.0.1:3307` y RabbitMQ en `127.0.0.1:5672`, con las credenciales de desarrollo de `server.env.variables`. La primera vez se crean las tablas y los triggers con `schema.sql`.

### Windows

Cada aplicación se abre en su propia terminal de PowerShell, dentro de su carpeta de `publish/windows`, y se configura con variables de entorno. Los valores son los de desarrollo del repositorio, con `localhost` en lugar de los nombres de servicio de Docker Compose. Si los servicios de Compose están en ejecución, detenerlos antes con `docker compose stop server payments statistics receipts`, porque usan los mismos puertos y las mismas colas.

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

El principal y pagos tienen que compartir `EDISON_JWT_CLAVE`, `EDISON_JWT_EMISOR` y `EDISON_JWT_DESTINATARIO`, y todos los servicios la misma `EDISON_CLAVE_INTERNA`. Las demás variables son opcionales y se describen en la sección de configuración de cada aplicación.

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

Desde la misma máquina, la API REST está disponible en `http://localhost:5001`.

El resto de las variables (puertos, carpetas, tiempo de confirmación, datos de prueba) son opcionales y usan los valores por defecto de las tablas de configuración. Las carpetas de imágenes y comprobantes se crean en la carpeta desde la que se ejecuta el servidor. El cliente se conecta por defecto a `127.0.0.1:5000`; si el servidor corre en otra máquina, definir `EDISON_SERVIDOR_IP`.

### Cerrar el servidor

Escribir `salir` en la consola del servidor y presionar Enter. El servidor cerrará todas las conexiones activas antes de terminar.

Con Docker, el comando se escribe en la consola abierta con `docker start -ai edison-server` o `docker attach edison-server` (ver [Docker Compose](#docker-compose)).

### Comprobantes de reservas

Al confirmarse una reserva se escribe `comprobante-{idReserva}.txt`, con el identificador, usuario, modelo y fecha de confirmación, en `EDISON_CARPETA_COMPROBANTES`. Cancelar una reserva pendiente interrumpe su temporizador y no genera comprobante. Cancelar una reserva que ya fue confirmada conserva el comprobante de esa confirmación.

Al cerrar el servidor se cancelan los temporizadores pendientes y se espera a que terminen las escrituras de comprobantes ya iniciadas. Si falla una escritura, se informa el error en la consola del servidor; la reserva conserva su estado confirmado.

**Limitación conocida:** al reiniciar el servidor, las reservas pendientes permanecen en
MySQL, pero no se vuelve a programar su procesamiento. No se confirman ni rechazan
automáticamente y mantienen la unidad ocupada hasta que el usuario las cancela.

---

## Docker

### Requisitos

- Docker instalado

### Docker Compose

El archivo `docker-compose.yml` define los servicios de la tabla de abajo. Las imágenes se compilan a partir del código fuente; la carpeta `publish/` no se utiliza en Docker. Desde la raíz de la solución:

1. Levantar la base de datos y RabbitMQ. El comando termina cuando ambos están listos para recibir conexiones:
   ```bash
   docker compose up -d --wait mysql rabbitmq
   ```
2. Crear el servidor. Compila la imagen con el código actual:
   ```bash
   docker compose up --no-start --build server
   ```
3. Iniciar el servidor con su consola:
   ```bash
   docker start -ai edison-server
   ```
   Muestra la salida desde el arranque y permite escribir `salir` para cerrarlo. Para dejar la consola sin detener el servidor, presionar Ctrl+P y luego Ctrl+Q. Para volver a ella:
   ```bash
   docker attach edison-server
   ```
4. En otra terminal, cuando el servidor muestre "Servidor escuchando en puerto 5000", ejecutar un cliente:
   ```bash
   docker compose run --rm --build client
   ```
   Se pueden abrir varios clientes ejecutando el comando en distintas terminales. Un mismo usuario puede iniciar sesión desde más de un cliente a la vez.

Como alternativa sin consola, `docker compose up -d mysql server` inicia ambos en segundo plano y la salida del servidor se consulta con `docker compose logs server`.

Para detener todo:

```bash
docker compose down
```

Para borrar también los datos de la base y los mensajes pendientes de RabbitMQ:

```bash
docker compose down -v
```

| Servicio | Variables | Puerto en el host |
|---|---|---|
| `mysql` | `server.env.variables` (+ `server.env`) | `3307` |
| `rabbitmq` | — (ver [RabbitMQ](#rabbitmq)) | `5672`, `15672` |
| `server` | `server.env.variables` (+ `server.env`) | `5000` (TCP), `5001` (REST), `5002` (gRPC) |
| `client` | `client.env.variables` (+ `client.env`) | — |
| `statistics` | `statistics.env.variables` (+ `statistics.env`) | `5003` (gRPC) |
| `payments` | `payments.env.variables` (+ `payments.env`) | `5004` (REST) |
| `admin` | `admin.env.variables` (+ `admin.env`) | — |
| `payments-client` | `payments-client.env.variables` (+ `payments-client.env`) | — |
| `receipts` | `receipts.env.variables` (+ `receipts.env`) | — (ver [Varias instancias con Docker](#servidor-de-comprobantes-de-venta)) |

### Configuración local y datos de prueba

Los archivos `server.env` y `client.env` redefinen valores sin modificar los archivos versionados (ver [Archivos de configuración y credenciales](#archivos-de-configuración-y-credenciales)). Sus valores tienen prioridad sobre los de `.env.variables`.

Por ejemplo, para iniciar el servidor con datos de prueba y con más tiempo para cancelar una reserva pendiente antes de que se resuelva, `server.env` contiene:

```
EDISON_CARGAR_DATOS=true
EDISON_TIEMPO_CONFIRMACION_SEGUNDOS=30
```

Los cambios del servidor se aplican al recrear su contenedor:

```bash
docker compose up --no-start --force-recreate server
docker start -ai edison-server
```

Los cambios de `client.env` se aplican en el próximo `docker compose run`.

Para cambiar el puerto, definir el mismo valor en `EDISON_PUERTO` (en `server.env`) y en `EDISON_SERVIDOR_PUERTO` (en `client.env`). Los clientes ejecutados con Docker Compose se conectan por la red interna y no requieren otro cambio; para conectarse desde fuera de Docker, modificar además la línea `ports` del servicio `server` en `docker-compose.yml`.

### Acceso a imágenes y comprobantes desde el host

El servidor guarda los archivos en carpetas del host montadas como volúmenes en `docker-compose.yml`. Las rutas dentro del contenedor se configuran con `EDISON_CARPETA_IMAGENES` y `EDISON_CARPETA_COMPROBANTES` en `server.env.variables`:

| Carpeta en el host | Carpeta en el contenedor | Contenido |
|---|---|---|
| `./Imagenes` | `/app/imagenes` | Imágenes de los modelos |
| `./Comprobantes` | `/app/comprobantes` | Comprobantes de reservas confirmadas |

Docker crea las carpetas al levantar el servidor si no existen. Ambas están en `.gitignore`.

El contenedor del servidor usa la zona horaria de Uruguay (`TZ=America/Montevideo`), para que las fechas de los comprobantes y del historial coincidan con la hora local.

El cliente también monta carpetas del host:

| Carpeta en el host | Carpeta en el contenedor | Uso |
|---|---|---|
| `./imgs` | `/app/imgs` (solo lectura) | Imágenes para subir al dar de alta o modificar un modelo |
| `./Descargas` | `/app/descargas` | Imágenes descargadas desde el cliente |

Para subir una imagen, copiala a `./imgs` y en el cliente ingresá la ruta `/app/imgs/nombre.jpg`. Para descargar, cuando el cliente pida la carpeta de destino, presioná Enter: la imagen se guarda en `/app/descargas` (`EDISON_CARPETA_DESCARGAS`). Ambas carpetas están en `.gitignore`.

### Imagen del servidor: multi-stage

`Edison.Server/Dockerfile`, que es el que usa Docker Compose, tiene dos etapas:

1. **`build`** (`mcr.microsoft.com/dotnet/sdk:8.0`): copia los `.csproj` del servidor y de `Edison.Common`, ejecuta `dotnet restore` y después copia el resto del código y ejecuta `dotnet publish --no-restore`. Como el restore va en una capa propia, al cambiar solo el código fuente esa capa sale de la caché.
2. **Final** (`mcr.microsoft.com/dotnet/aspnet:8.0`): recibe únicamente la salida de `dotnet publish` mediante `COPY --from=build`. La imagen base es `aspnet` y no `runtime`, porque el servidor expone REST y gRPC con ASP.NET Core y necesita `Microsoft.AspNetCore.App`.

`Edison.Server/Dockerfile.single-stage` es la receta de referencia para la comparación: hace los mismos pasos de restore y publish sobre el SDK, pero ejecuta el servidor en esa misma imagen. Las dos recetas comparten las capas de build, así que contienen el mismo publish. Variables, carpetas y puertos son iguales en ambas.

Para construir las dos recetas desde el mismo commit y comparar los tamaños, desde la raíz de la solución:

```bash
docker build -f Edison.Server/Dockerfile.single-stage -t edison-server:single .
docker build -f Edison.Server/Dockerfile -t edison-server:multi .
docker image inspect -f '{{.Size}}' edison-server:single edison-server:multi
docker image ls edison-server
```

Medición del 14/11/2026 con Docker 29.5.3 (almacén de imágenes containerd), plataforma `linux/arm64`, SDK 8.0.428 y runtime ASP.NET Core 8.0.34:

| Imagen | Base | Tamaño de contenido (`inspect .Size`) | Uso de disco (`image ls`) |
|---|---|---|---|
| `edison-server:single` | `sdk:8.0` (`sha256:1b955f17…`) | 436.595.289 B (437 MB) | 1,56 GB |
| `edison-server:multi` | `aspnet:8.0` (`sha256:dccacae9…`) | 91.231.238 B (91,2 MB) | 357 MB |

El tamaño de contenido es lo que se descarga del registro (capas comprimidas). El uso de disco suma además las capas descomprimidas. La imagen multi-stage ocupa un **79 %** menos de contenido (−345 MB) y un **77 %** menos de disco.

La diferencia está en lo que la imagen final deja afuera. Tamaños sin comprimir medidos con `du` dentro de cada imagen:

| Contenido | `single` | `multi` |
|---|---|---|
| `/usr/share/dotnet`: SDK (414 MB), runtimes compartidos (102 MB) y otros componentes del SDK | 607 MB | 102 MB (solo runtimes) |
| Caché de NuGet del restore (`/root/.nuget/packages`) | 108 MB | — |
| Código fuente y `bin`/`obj` (`/src`) | 11 MB | — |
| Aplicación publicada | 3,5 MB | 3,5 MB |

Las bases explican casi toda la diferencia: `sdk:8.0` pesa 336 MB de contenido y `aspnet:8.0`, 89,8 MB. Sobre su base, la imagen multi-stage agrega 1,5 MB (el publish comprimido). La single-stage agrega 101 MB, porque además del publish conserva la caché de NuGet y el código fuente. Los valores dependen de la plataforma y de la versión de las imágenes base: en `linux/amd64` o con otra etiqueta los números cambian.

### RabbitMQ

El servicio `rabbitmq` (imagen `rabbitmq:4.1.8-management`, contenedor `edison-rabbitmq`) distribuye los eventos del servidor principal a los servicios que los consumen. El servidor espera a que RabbitMQ esté listo antes de arrancar.

#### Topología

Los exchanges, colas y bindings se definen en `rabbitmq/definitions.json`. `rabbitmq/rabbitmq.conf` indica a RabbitMQ que cargue ese archivo al arrancar, antes de aceptar conexiones. Así las colas existen aunque sus consumidores todavía no se hayan iniciado: un exchange fanout descarta en silencio los mensajes si no tiene colas enlazadas.

| Exchange (fanout) | Cola | Consumidor |
|---|---|---|
| `ventas` | `estadisticas.ventas` | Servidor de estadísticas |
| `ventas` | `comprobantes.ventas` | Servidor de comprobantes |
| `reservas` | `estadisticas.reservas` | Servidor de estadísticas |
| `vehiculos` | `estadisticas.vehiculos` | Servidor de estadísticas |

Cada exchange agrupa una familia de eventos (ver los contratos en `Edison.Common/Events`). Cada servicio enlaza una cola propia solo a las familias que le interesan. Varias instancias del servidor de comprobantes pueden consumir de `comprobantes.ventas` y se reparten los mensajes.

Las cuatro colas son de tipo **quorum**: son durables, guardan siempre los mensajes en disco y admiten `delivery-limit`. Quien declare estas colas desde el código debe usar los mismos parámetros: `durable: true`, `exclusive: false`, `autoDelete: false` y el argumento `x-queue-type: quorum`. Los mensajes se publican persistentes (`Persistent = true`).

Cada cola consumidora tiene además una cola de errores (DLQ) con su mismo nombre terminado en `.dlq` (por ejemplo `estadisticas.ventas.dlq`), enlazada al exchange `edison.dlx` (tipo `direct`) con su nombre como routing key. Ver [Consumo de eventos](#consumo-de-eventos).

Para cambiar la topología, editar `definitions.json` y reiniciar el contenedor: `docker compose restart rabbitmq`.

#### Usuario y conexión

Cuando RabbitMQ carga definiciones al arrancar, no crea el usuario por defecto (`guest`) ni el de `RABBITMQ_DEFAULT_USER`. Por eso el usuario se declara en `definitions.json`, con la contraseña hasheada:

| Dato | Valor de desarrollo |
|---|---|
| Usuario | `edison` |
| Contraseña | `edison_dev` |
| Host desde otros contenedores | `rabbitmq:5672` |
| Host desde el equipo | `localhost:5672` |

Las aplicaciones reciben estos datos por las variables `RABBITMQ_HOST`, `RABBITMQ_PORT`, `RABBITMQ_USER` y `RABBITMQ_PASSWORD`, definidas en `server.env.variables`.

Para usar otra contraseña, generar su hash con el contenedor en ejecución, reemplazar `password_hash` en `definitions.json`, reiniciar el contenedor y definir la misma contraseña en `RABBITMQ_PASSWORD` (en `server.env`):

```bash
docker exec edison-rabbitmq gosu rabbitmq rabbitmqctl hash_password <nueva-contraseña>
```

Los comandos de diagnóstico se ejecutan como el usuario `rabbitmq` (`gosu rabbitmq ...`), igual que el healthcheck del compose. Ejecutados como root durante el arranque, crean el archivo `.erlang.cookie` con otro dueño y el broker termina con un error `eacces`.

#### Interfaz web

La interfaz de administración está en <http://localhost:15672> (usuario `edison`, contraseña `edison_dev`). En **Queues and Streams** se ven las colas y la cantidad de mensajes pendientes. La misma información se obtiene por consola:

```bash
docker exec edison-rabbitmq gosu rabbitmq rabbitmqctl list_queues name type messages
```

#### Persistencia

Los datos de RabbitMQ se guardan en el volumen `rabbitmq-data`. RabbitMQ los organiza según el nombre del nodo (`rabbit@<hostname>`), por eso el servicio tiene `hostname: rabbitmq` fijo: con otro hostname, un contenedor nuevo no encuentra las colas ni los mensajes anteriores. Los mensajes pendientes se conservan con `docker compose restart rabbitmq` y con `docker compose down` sin `-v`.

#### Publicación de eventos

El servidor no publica los eventos directamente: los guarda en la tabla `Outbox` dentro de la misma transacción que el cambio que los origina. Si la operación hace rollback, no queda ni el cambio ni el evento. Una tarea del servidor, que arranca y se detiene con él, publica los pendientes:

1. Lee hasta 50 eventos pendientes cuyo próximo intento ya llegó, en el orden en que se guardaron.
2. Publica cada uno en su exchange como mensaje persistente, con `MessageId` igual al `eventId` y `mandatory: true`.
3. Espera la confirmación del broker (publisher confirms). Marca el evento como enviado solo si el broker lo confirmó y el mensaje llegó a alguna cola.
4. Si el broker lo rechaza, el mensaje no tiene ruta (exchange sin colas) o el exchange no existe, el evento queda pendiente: se suma un intento, se guarda el error en `LastError` y se reintenta a los 5 segundos con el mismo `eventId`. La espera es por evento: mientras tanto se siguen publicando los demás pendientes, así que un evento que falla puede quedar después de otros guardados más tarde.

Si RabbitMQ no está disponible, la tarea reintenta la conexión cada 5 segundos y el servidor sigue atendiendo clientes. Los pendientes se conservan en la base y se publican al reiniciar el servidor o cuando vuelve el broker.

| Columna de `Outbox` | Contenido |
|---|---|
| `EventId` | Identificador único del evento (`UNIQUE`) |
| `Exchange` | Exchange de destino: `vehiculos`, `reservas` o `ventas` (`EventExchanges`) |
| `EventType` | Tipo de evento, por ejemplo `reserva.confirmada` |
| `Payload` | Evento completo en JSON (`EventCodec`) |
| `State` | `0` pendiente, `1` enviado |
| `Attempts`, `LastError` | Intentos fallidos y último error |
| `NextAttemptAt` | Fecha a partir de la cual se reintenta un evento que falló (`NULL` si nunca falló) |
| `CreatedAt`, `SentAt` | Fecha en que se guardó y en que se confirmó el envío |

Para ver los pendientes:

```bash
docker compose exec mysql mysql -u edison -p edison -e "SELECT EventId, Exchange, EventType, Attempts, LastError FROM Outbox WHERE State = 0;"
```

La entrega es al menos una vez: si el servidor se detiene entre la confirmación del broker y el marcado como enviado, el evento se vuelve a publicar con el mismo `eventId`. Los consumidores descartan los repetidos por `eventId`.

Para guardar un evento desde una operación, se usa `IOutboxRepository.AddAsync` con la conexión y la transacción de esa operación:

```csharp
await using MySqlConnection conn = await db.OpenAsync();
await using MySqlTransaction tx = await conn.BeginTransactionAsync();
// cambio de negocio con la misma conexión y transacción
await outboxRepository.AddAsync(conn, tx, EventExchanges.Reservations, evento);
await tx.CommitAsync();
```

`AddAsync` valida el evento con `EventCodec`: si es inválido lanza `JsonException` antes del commit.

#### Consumo de eventos

Los servicios consumen los eventos con `EventConsumer<TPayload>`, del proyecto `Edison.Messaging`. Cada servicio indica su cola y una función que procesa el evento:

```csharp
var consumer = new EventConsumer<SaleEventPayload>(host, port, user, password,
    "comprobantes.ventas", "edison-comprobantes", async (evento, token) =>
    {
        // procesar evento.Payload; evento.EventId sirve para descartar repetidos
    });
await consumer.RunAsync(cancellationToken);
```

El consumidor recibe un mensaje por vez (`prefetch 1`) con confirmación manual (`autoAck: false`):

| Resultado | Respuesta al broker | Qué pasa con el mensaje |
|---|---|---|
| La función termina sin error | `ack` | Se elimina de la cola |
| La función lanza una excepción | `nack` con reencolado | Vuelve al final de la cola y se reintenta; cuenta como una entrega más |
| El mensaje no cumple el contrato (`EventCodec`) | `reject` sin reencolado | Va directo a la DLQ, porque reintentarlo no lo arregla |
| El consumidor se detiene o se corta la conexión antes del `ack` | ninguna | El broker lo vuelve a entregar a otra instancia o al reconectar, con el mismo `eventId` |

Como un mensaje puede entregarse más de una vez, cada servicio descarta los repetidos por `eventId`. Si se pierde la conexión con RabbitMQ, el consumidor reintenta cada 5 segundos.

**Límite de entregas y DLQ.** No hay reintentos programados en el código: los maneja RabbitMQ con una política por cola, definida en `definitions.json` (`policies`):

| Parámetro | Valor | Efecto |
|---|---|---|
| `delivery-limit` | `5` | Se permiten 5 reentregas: la entrega original más 5 reintentos (6 en total). En la siguiente falla el mensaje pasa a la DLQ |
| `dead-letter-exchange` | `edison.dlx` | Exchange al que se mandan los mensajes que fallan |
| `dead-letter-routing-key` | `<cola>.dlq` | Lleva el mensaje a la DLQ de su cola |
| `dead-letter-strategy` | `at-least-once` | El mensaje no se borra de la cola original hasta que la DLQ lo confirma |
| `overflow` | `reject-publish` | Requerido por `at-least-once` |

Se usan políticas y no argumentos de la cola para que los consumidores declaren la cola solo con `x-queue-type: quorum`: si los argumentos no coinciden con los de la cola existente, RabbitMQ rechaza la declaración. Para cambiar el límite, editar la política en `definitions.json` y reiniciar RabbitMQ; las colas y sus mensajes se conservan.

**Inspeccionar errores.** En la interfaz web (<http://localhost:15672>):

1. **Queues and Streams**: las colas con política muestran su nombre (`dlx-...`) en *Features*. La columna *Ready* de cada `.dlq` indica cuántos mensajes fallaron.
2. Entrar a la DLQ y abrir **Get messages**, con *Ack Mode* en **Nack message requeue true** para que el mensaje no se borre al verlo.
3. Cada mensaje conserva el payload y el `message_id` (igual al `eventId`). El encabezado `x-death` indica la cola de origen (`queue`), el motivo (`reason`: `delivery_limit` si superó el límite, `rejected` si no cumplía el contrato) y la fecha.

Las políticas se ven en **Admin → Policies**. Por consola:

```bash
docker exec edison-rabbitmq gosu rabbitmq rabbitmqctl list_queues name policy messages
docker exec edison-rabbitmq gosu rabbitmq rabbitmqctl list_policies
```

**Reprocesar un mensaje.** Una vez corregida la causa, copiar el payload y el `message_id` del mensaje desde **Get messages** y publicarlo de nuevo desde **Exchanges** → exchange de origen (el `exchange` de `x-death`) → **Publish message**, con la propiedad `message_id` igual al `eventId` y `delivery_mode` = 2. Después, sacarlo de la DLQ con **Get messages** y *Ack Mode* en **Ack message requeue false**. Como conserva el `eventId`, si ya se había procesado el consumidor lo descarta.

#### Carga inicial de estadísticas (snapshot)

El servidor de estadísticas no tiene acceso a MySQL. Para conocer los datos anteriores a su primer evento pide al principal una copia del catálogo, las reservas y las ventas. El contrato está en `protos/snapshot.proto`, compartido por los dos servicios.

La copia se pide con `Snapshot.GetSnapshot` en el puerto gRPC del principal (`EDISON_PUERTO_GRPC`, `5002` por defecto). Igual que el servicio de pagos, estadísticas se autentica enviando `EDISON_CLAVE_INTERNA` en el header `x-internal-key`; sin la clave o con una clave distinta, el principal responde `Unauthenticated`.

| Sección | Contenido |
|---|---|
| `vehicles` | Todos los modelos, también los dados de baja (`is_active = false`), con su `version` |
| `reservations` | Todas las reservas, en cualquier estado, con su `version`. `reserved_price` falta en las reservas anteriores a la migración 001, cuyo precio histórico no se puede recuperar |
| `sales` | Todas las ventas, con el nombre y la descripción del vehículo al momento de vender y `reservation_version`, la versión de la reserva después de la venta |

`contract_version` es el mismo `ContractVersion` de los eventos y `version` es el mismo valor que viaja como `EntityVersion`, así que la copia y los eventos se comparan directamente.

**Lectura consistente.** El principal lee las tres tablas en una sola transacción `START TRANSACTION WITH CONSISTENT SNAPSHOT, READ ONLY`: las tres consultas ven la base tal como estaba al comenzar la transacción, aunque mientras tanto se confirmen reservas o ventas. Las lecturas no bloquean filas, así que la copia no frena la operación del sistema. Una venta aparece en la copia junto con su reserva en estado vendida, o no aparece ninguna de las dos.

**Frontera temporal.** La copia representa la base en el instante `taken_at`. Lo que se confirmó después no está en la copia, pero sí en las colas de estadísticas: son durables y existen desde que arranca RabbitMQ, así que acumulan los eventos aunque el servicio todavía no consuma. Por eso estadísticas pide la copia y recién después empieza a consumir, sin perder eventos.

**Conciliación de eventos acumulados.** Al consumir, algunos eventos ya están reflejados en la copia y otros no. Estadísticas los aplica con estas reglas:

| Evento | Regla |
|---|---|
| Vehículo o reserva | Se aplica solo si `EntityVersion` es mayor que la versión guardada; si no, se descarta. El payload trae el estado completo, así que un evento viejo que llega tarde no pisa uno más nuevo |
| Venta | Se identifica por `saleId`. Si ya existe se descarta; si no, se agrega y la reserva pasa a vendida con versión `ReservationVersion`, si es mayor que la guardada |

Una venta confirmada durante la lectura termina igual en los dos casos posibles:

- Si se confirmó antes de que empezara la lectura, la copia ya trae la venta y la reserva vendida; el evento llega después y se descarta por `saleId`.
- Si se confirmó después, la copia trae la reserva confirmada con versión *n* y sin venta; el evento trae `ReservationVersion` *n + 1*, agrega la venta y pasa la reserva a vendida.

La venta no genera un evento de reserva aparte: el evento `venta.registrada` es el que cambia el estado de la reserva en estadísticas.

Los triggers de reservas incrementan `Version` del vehículo al cambiar `reserved_units`, pero ese cambio no genera un evento de vehículo, por lo que estadísticas cuenta las reservas confirmadas a partir de las reservas y no de ese campo. Las versiones que recibe estadísticas pueden tener saltos; la regla de aplicar solo versiones mayores no depende de que sean consecutivas.

#### Servidor de estadísticas: estado en JSON

El servidor de estadísticas (`Edison.Statistics`) no tiene base de datos. Guarda su estado en un archivo JSON propio, dentro del volumen `statistics-data`.

| Variable | Uso | Valor en `statistics.env.variables` |
|---|---|---|
| `EDISON_PRINCIPAL_GRPC` | Dirección gRPC del principal, para pedir el snapshot | `http://server:5002` |
| `EDISON_CLAVE_INTERNA` | Clave enviada en `x-internal-key`; la misma del principal | `edison-clave-interna-dev` |
| `EDISON_ESTADISTICAS_ARCHIVO` | Ruta del archivo de estado | `/app/datos/estadisticas.json` |
| `EDISON_ESTADISTICAS_PUERTO_GRPC` | Puerto de las consultas gRPC de estadísticas | `5003` |
| `RABBITMQ_HOST`, `RABBITMQ_PORT`, `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | Conexión al broker | Los mismos del principal |

**Arranque.**

1. Declara sus colas (`estadisticas.ventas`, `estadisticas.reservas`, `estadisticas.vehiculos`) y sus bindings. Desde ese momento todo evento publicado queda guardado en las colas. Si RabbitMQ no responde, reintenta cada 5 s.
2. Si el archivo **no existe**, pide el snapshot al principal (reintenta cada 5 s si está caído), lo guarda en el archivo y recién después queda listo para procesar eventos.
3. Si el archivo **existe y es válido**, lo carga y **no pide snapshot**: arranca aunque el principal esté caído.
4. Si el archivo **existe pero está dañado o no se puede leer** (JSON inválido, archivo vacío, secciones faltantes, permisos), muestra el motivo y termina con código 1 sin consumir eventos. No lo reemplaza por un estado vacío ni pide otro snapshot: los mensajes pendientes quedan en las colas sin ACK. Si está dañado, indica la reconstrucción; si es un problema de permisos, el archivo está sano y alcanza con corregir los permisos y reiniciar.

**Contenido del archivo.** Vehículos, reservas y ventas con sus versiones (las mismas del snapshot y de `EntityVersion`), la fecha del snapshot y los `eventId` ya procesados. El estado y los `eventId` están en el mismo archivo, así que se guardan juntos: no puede quedar registrado el efecto de un evento sin su `eventId`, ni al revés.

**Escritura segura.** Cada guardado escribe `estadisticas.json.tmp`, lo baja a disco y lo renombra sobre `estadisticas.json`. El renombrado reemplaza el archivo en un solo paso: si el proceso muere a mitad de la escritura, queda el archivo anterior completo y un `.tmp` que se ignora (y se pisa en el próximo guardado). Las lecturas y escrituras pasan de a una por un lock. Si un guardado falla, el servicio deja de aceptar cambios hasta reiniciarse, porque la memoria ya no coincide con el archivo.

**Reconstrucción del estado de estadísticas.** Solo si el archivo está dañado y se quiere volver a generar desde el principal:

```powershell
docker compose stop statistics
# Guardar el archivo dañado para analizarlo, en vez de borrarlo
docker compose run --rm --no-deps --entrypoint sh statistics -c 'mv /app/datos/estadisticas.json /app/datos/estadisticas.json.danado-$(date +%Y%m%d%H%M%S)'
docker compose up -d statistics
```

Con el archivo movido, el servicio arranca como la primera vez: declara las colas, pide un snapshot nuevo y lo guarda. Los eventos que siguen en las colas se concilian con las reglas de versión de la tabla anterior, así que no se cuentan dos veces.

#### Servidor de estadísticas: consumo y cálculo

Con el estado inicial guardado, el servicio consume las tres colas con `EventConsumer` (un consumidor por cola, `prefetch 1`). Cada evento se procesa así:

1. Si su `eventId` ya está en el archivo, se descarta (reentrega o republicación del outbox).
2. Si no, se aplica con las reglas de conciliación de la carga inicial: vehículos y reservas solo con una `EntityVersion` mayor que la guardada; ventas por `saleId`.
3. El cambio y el `eventId` se guardan juntos en el archivo (escritura atómica).
4. Recién después se hace el `ack`. Si el proceso muere entre el guardado y el `ack`, el broker reentrega el mensaje y el paso 1 lo descarta.

**Venta y reserva en colas distintas.** La venta llega por `estadisticas.ventas` y la confirmación de su reserva por `estadisticas.reservas`, sin orden garantizado entre las dos. La venta también pasa la reserva a vendida con versión `ReservationVersion`; si la reserva todavía no existía, la crea con los datos de la venta. Así, una confirmación que llega después tiene una versión menor, se descarta y no revive la reserva.

**Bajas.** `vehiculo.eliminado` deja el modelo con `isActive: false`. Sus reservas y ventas se conservan, así que el modelo sigue apareciendo en el ranking y su facturación histórica sigue contando.

**Estadísticas.** No se guardan contadores: se calculan a partir de las entidades guardadas, por lo que el orden de los eventos no cambia el resultado.

| Dato | Cálculo |
|---|---|
| Reservas confirmadas | Reservas en estado confirmada sin venta asociada. Una cancelación de una reserva pendiente no las modifica |
| Ventas | Cantidad de ventas registradas |
| Facturación | Suma de los importes de las ventas, guardados al vender: un cambio de precio posterior no la modifica |
| Ranking | Todos los modelos que aparecen en algún evento (también los dados de baja), ordenados por cantidad de ventas y, si empatan, por nombre |

Cada cambio aplicado genera un aviso interno (`StatisticsChangeNotifier`) con las estadísticas del modelo y las generales, al que se suscribe el streaming. El servicio también lo muestra en consola:

```
Evento venta.registrada aplicado. Volt S: 2 confirmadas, 1 ventas, facturado 28000. Total: 2 confirmadas, 1 ventas, facturado 28000.
```

**Error al guardar.** Si el archivo no se puede escribir (permisos, disco), el servicio se detiene sin `ack` y termina con código 1. El mensaje queda en la cola para el próximo arranque: reintentarlo no arreglaría el archivo y, al superar el límite de entregas, lo mandaría a la DLQ.

#### Servidor de estadísticas: consultas gRPC

Con el estado cargado, el servicio expone el servicio `Statistics` (contrato en `protos/statistics.proto`) en el puerto `EDISON_ESTADISTICAS_PUERTO_GRPC` (`5003`), en paralelo con el consumo de eventos. No pide autenticación: la letra no exige login para el cliente administrativo, así que se asume que el puerto solo es accesible desde la red del sistema.

| Método | Pedido | Respuesta |
|---|---|---|
| `GetGeneral` | `model_name`, `from`, `to` (los tres opcionales) | Confirmadas, cantidad de ventas, facturación, ranking y la lista de ventas que cumplen el filtro |
| `GetModel` | `model_name` | Estadísticas del modelo: activo, confirmadas, ventas y facturación |
| `WatchModel` | `model_name` | Stream: el estado actual del modelo y después uno nuevo por cada cambio |
| `ListModels` | — | Los modelos conocidos (también los dados de baja), ordenados por nombre, con `is_active`. Es liviano: no trae ventas ni totales |

**Filtros de `GetGeneral`.**

- Sin filtros devuelve todo el histórico.
- `from` y `to` son `google.protobuf.Timestamp`, es decir, instantes en UTC. Se comparan con la fecha de cada venta (`soldAt`) y **los dos extremos son inclusivos**: una venta exactamente en `from` o en `to` entra. Las fechas de la respuesta también van en UTC; el cliente las convierte a su zona (el sistema usa `America/Montevideo`, UTC−3). Por ejemplo, para "todo el 5/11 en Montevideo": `from = 2026-11-05T00:00:00-03:00`, `to = 2026-11-05T23:59:59-03:00`.
- Si `from` es posterior a `to` responde `InvalidArgument`. Con uno solo de los dos, el otro lado queda abierto.
- El modelo y las fechas filtran **solo ventas y facturación**. Las confirmadas son siempre las actuales: no tienen fecha de venta ni se reconstruye un total histórico de confirmaciones.
- Los importes son los de cada venta, nunca el precio actual del vehículo.

**Modelos.** Un modelo que no existe ni tiene ventas responde `NotFound`; un nombre vacío en `GetModel`/`WatchModel` responde `InvalidArgument`. Los modelos dados de baja se pueden consultar y seguir (`is_active: false`). `is_active` viene vacío solo si el modelo aparece en ventas pero no hay datos del vehículo.

**Streaming (`WatchModel`).** El servicio se suscribe al aviso interno antes de leer el estado inicial, así no se pierde un cambio que llegue en el medio. Cada mensaje lleva el estado completo del modelo, leído en el momento de enviarlo: si llegan varios cambios seguidos se puede mandar solo el último, y no se repite un estado igual al anterior. Los cambios de otros modelos no se envían. El stream termina cuando el cliente cancela, cuando vence su deadline o si se corta la conexión; en todos los casos se libera la suscripción (la consola muestra `Suscripciones activas: N`). Si el servicio se cierra, los streams abiertos terminan con `Unavailable`.

**Límites.** La respuesta de `GetGeneral` incluye la lista de ventas y viaja en un solo mensaje, que el cliente gRPC acepta hasta 4 MB por defecto (unas 20.000 ventas). Para más ventas habría que paginar o subir `MaxReceiveMessageSize` en el cliente.

#### Cliente administrativo

`Edison.AdminClient` es una consola que muestra las estadísticas consultando al servidor de estadísticas por gRPC (`protos/statistics.proto`). No accede a MySQL ni calcula nada: todo lo que muestra sale del servicio.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_ESTADISTICAS_GRPC` | URL del servicio gRPC de estadísticas | `http://localhost:5003` |

Docker Compose usa `admin.env.variables` (+ `admin.env`), que apunta a `http://statistics:5003`. Con el servidor de estadísticas levantado:

```bash
docker compose run --rm --build admin
```

Se pueden abrir varios clientes administrativos a la vez, cada uno con su propia suscripción.

**1. Ver estadísticas de un modelo en vivo.** Muestra los modelos que devuelve `ListModels`, ordenados por nombre; incluye los dados de baja, marcados `(inactivo)`. Al elegir uno se abre un `WatchModel`: la pantalla muestra estado, reservas confirmadas, ventas y facturación, y se redibuja sola con cada cambio, sin volver a consultar.

- Enter: cambia de modelo. La suscripción anterior se cancela y el cliente espera a que termine antes de abrir la nueva, así una actualización del modelo anterior ya no se muestra.
- `0` + Enter: vuelve al menú y cancela la suscripción.

**2. Consulta general.** Pide modelo, desde y hasta. Los tres son opcionales: un campo vacío no filtra.

- Fechas en hora local (`America/Montevideo`), con el formato `dd/MM/yyyy` o `dd/MM/yyyy HH:mm`. Se envían al servicio en UTC.
- "Desde" sin hora empieza a las 00:00; "Hasta" sin hora llega hasta el final de ese día. Por ejemplo, desde `05/11/2026` hasta `05/11/2026` es todo el 5 de noviembre.
- Una fecha mal escrita se vuelve a pedir.
- Muestra totales (confirmadas, ventas y facturación), el ranking y la lista de ventas. Igual que en el servicio, las fechas y el modelo filtran ventas y facturación; las confirmadas son siempre las actuales.

**Errores.** Las consultas tienen un deadline de 5 segundos. Si el servicio no responde, o se cae con una vista en vivo abierta, se muestra "El servicio de estadísticas no está disponible" y se vuelve al menú. Los errores de validación muestran el mensaje del servicio, por ejemplo un modelo inexistente o "desde" posterior a "hasta". El programa no se cierra por un error del servicio.

#### Servidor de pagos: solicitudes de pago

El servicio de pagos (`Edison.Payments`) expone una API REST en el puerto `EDISON_PAGOS_PUERTO_REST` (`5004`). Guarda sus intentos en las tablas propias `PaymentAttempts` y `PendingPaymentActions`, dentro de la misma base MySQL, y no lee las tablas de usuarios, vehículos ni reservas del principal. Para autorizar un pago llama por gRPC al principal (`Payments.InitiatePayment`).

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_PAGOS_PUERTO_REST` | Puerto HTTP de la API de pagos | `5004` |
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` | Conexión a MySQL, igual que en el principal | **requeridas** (salvo `DB_PORT`, `3306`) |
| `EDISON_JWT_CLAVE` | Clave de firma de los tokens, de al menos 32 caracteres | **requerida** |
| `EDISON_JWT_EMISOR` | Emisor esperado (`iss`) | `edison` |
| `EDISON_JWT_DESTINATARIO` | Destinatario esperado (`aud`) | `edison` |
| `EDISON_PRINCIPAL_GRPC` | Dirección gRPC del principal, para autorizar pagos | **requerida** |
| `EDISON_CLAVE_INTERNA` | Clave enviada en `x-internal-key`; la misma del principal | **requerida** |

Docker Compose usa `payments.env.variables` (+ `payments.env`), con los mismos valores JWT y la misma `EDISON_CLAVE_INTERNA` que `server.env.variables`, y `EDISON_PRINCIPAL_GRPC=http://server:5002`.

**Almacenamiento propio.** Pagos se conecta a la misma base y con el mismo usuario MySQL que el principal, pero sus consultas solo usan `PaymentAttempts` y `PendingPaymentActions` (`Edison.Payments/Persistence/PaymentRepository.cs`). No hay un usuario MySQL aparte con permisos restringidos: que no toque las tablas del principal lo garantiza el código, no la base.

**Autenticación.** Cada pedido lleva el token que emite el principal en `POST /auth/login`, en el header `Authorization: Bearer <token>`. El servicio valida firma, emisor, destinatario y vencimiento, y toma el usuario del claim `sub`: el usuario nunca viaja en el cuerpo. Sin token, o con uno inválido o vencido, responde `401` y no crea ninguna fila.

**Crear un intento.** `POST /payments` con el cuerpo:

```json
{ "reservationId": "11111111-1111-1111-1111-111111111111", "requestKey": "6f1c2a9e-3b7d-4c55-9a10-2d8e4b7f0c31" }
```

Antes de crear el intento, el servicio:

1. Busca la `requestKey` del usuario. Si ya existe, responde con ese intento (o `409` si era de otra reserva) sin consultar al principal, así un reintento devuelve lo mismo aunque la reserva haya cambiado de estado.
2. Le pregunta al principal por gRPC (`CheckEligibility`, solo lectura) si la reserva admite un pago: que exista, sea del usuario del token, esté confirmada, tenga importe reservado y no tenga otro intento activo. Si no la admite, responde `404` o `409` y no crea ninguna fila.

El intento se guarda en estado `Pending` antes de la autorización, que se pide recién al procesarlo. La respuesta tiene el formato descripto en [Consultar pagos](#consultar-pagos):

```json
{ "attemptId": "46e4b216-ccc7-4ffa-8d2e-51a17fc609db", "reservationId": "11111111-1111-1111-1111-111111111111", "requestKey": "6f1c2a9e-3b7d-4c55-9a10-2d8e4b7f0c31", "state": "Pending", "processing": "NotRequested", "authorizedAmount": null, "denialCode": null, "notification": null, "release": null, "createdAt": "2026-11-16T19:46:10", "processedAt": null }
```

| Respuesta | Cuándo |
|---|---|
| `201 Created` | Intento nuevo. El header `Location` apunta a `/payments/{attemptId}` |
| `200 OK` | Reintento: el mismo usuario ya mandó esa `requestKey` con la misma reserva. Devuelve el intento existente |
| `409 conflict` | El mismo usuario ya usó esa `requestKey` con otra reserva |
| `404 not_found` | La reserva no existe o es de otro usuario. No se distingue un caso del otro |
| `409 not_eligible` | La reserva no está confirmada, ya se vendió, no tiene importe reservado o ya tiene un pago en curso o acreditado. `message` dice cuál de los motivos es |
| `422 invalid_data` | `reservationId` vacío, o `requestKey` vacía o de más de 100 caracteres |
| `503 temporary_failure` | El principal no responde (gRPC `Unavailable` o `DeadlineExceeded`). No se crea el intento: se puede reintentar con la misma `requestKey` |
| `500 internal_error` | El principal rechazó la consulta por otro motivo, por ejemplo `Unauthenticated` si `EDISON_CLAVE_INTERNA` no coincide |
| `401 unauthorized` | Token ausente, inválido o vencido |

La elegibilidad se revisa al crear el intento y de nuevo al autorizarlo: entre un momento y otro la reserva puede cancelarse o pagarse por otro intento, y en ese caso el procesamiento termina en `AuthorizationDenied`.

Los errores usan el mismo formato que el principal: `{ "code": "...", "message": "..." }`.

**Correlación entre cliente y servidor.** La `requestKey` la genera el cliente, una por cada solicitud de pago (se recomienda un GUID), y la reutiliza sin cambios en cada reintento de esa solicitud, por ejemplo si se cortó la conexión o no llegó la respuesta. El servidor la vincula al usuario con la restricción `UNIQUE (RequestingUsername, RequestKey)`, así que:

- un reintento devuelve el mismo `attemptId` y no crea otro intento, aunque lleguen dos pedidos iguales al mismo tiempo;
- dos usuarios pueden usar la misma clave sin chocar, y ninguno se entera de las claves del otro;
- reutilizar una clave para otra reserva se rechaza con `409`, en lugar de devolver un intento que no corresponde.

El `attemptId` lo genera el servidor e identifica el intento de ahí en adelante: es el `attempt_id` que se envía al principal en `InitiatePayment`. Los intentos quedan en MySQL, así que siguen existiendo después de reiniciar el servicio.

**Procesar el pago.** `POST /payments/{attemptId}/process` con el resultado simulado que se quiere para la demo:

```json
{ "outcome": "accredited" }
```

`outcome` acepta `accredited` o `rejected` (sin distinguir mayúsculas). El cuerpo no lleva importe: si trae otros campos, como `amount`, se ignoran. El servicio:

1. Guarda el `outcome` elegido en el intento. Si ya había uno guardado, usa ese y descarta el nuevo.
2. Pide la autorización al principal con el `attemptId` persistido y el usuario del token. El principal responde con el importe reservado de la reserva.
3. Guarda el resultado definitivo y, en la misma transacción, la acción pendiente que le corresponde.

| Estado final | Cuándo | `authorizedAmount` | Acción pendiente |
|---|---|---|---|
| `Accredited` | El principal autorizó y se eligió `accredited` | Importe reservado | Webhook de acreditación |
| `Rejected` | El principal autorizó y se eligió `rejected` | Importe reservado | Liberación del intento |
| `AuthorizationDenied` | El principal no autorizó | `null` | Ninguna |

Un intento denegado no se simula como pago: no queda acreditado ni rechazado. El motivo que dio el principal queda guardado y se devuelve en `denialCode` (en los demás estados es `null`):

| `denialCode` | Motivo |
|---|---|
| `ReservationNotFound` | La reserva no existe o es de otro usuario |
| `InvalidState` | La reserva todavía no está confirmada |
| `AlreadySold` | La reserva ya se vendió |
| `AmountNotAvailable` | La reserva no tiene importe reservado |
| `ConflictingAttempt` | Ya hay otro intento activo sobre la reserva |

Para volver a intentarlo hay que crear un intento nuevo, con otra `requestKey`.

El resultado se guarda una sola vez. Procesar de nuevo un intento que ya tiene estado final devuelve ese mismo estado, aunque se envíe otro `outcome`.

| Respuesta | Cuándo |
|---|---|
| `200 OK` | Devuelve el intento con su estado final |
| `503 temporary_failure` | El principal no responde (gRPC `Unavailable` o `DeadlineExceeded`). El intento sigue `Pending` con el `outcome` guardado; la [recuperación](#servidor-de-pagos-recuperación-de-pendientes) lo termina sola cuando el principal vuelve |
| `500 internal_error` | El principal rechazó la llamada por otro motivo, por ejemplo `Unauthenticated` si `EDISON_CLAVE_INTERNA` no coincide. Hay que revisar la configuración. El intento sigue `Pending` y la recuperación lo reintenta |
| `404 not_found` | El intento no existe o es de otro usuario |
| `422 invalid_data` | `outcome` ausente o distinto de `accredited` / `rejected` |
| `401 unauthorized` | Token ausente, inválido o vencido |

Ejemplo, para una reserva con importe reservado de `28000`:

```json
{ "attemptId": "e8cdc302-eb43-4cd5-8b08-f3558b707d32", "reservationId": "93c2f40e-174a-474e-92a5-8222c80e9229", "requestKey": "k-byd", "state": "Accredited", "processing": "Completed", "authorizedAmount": 28000, "denialCode": null, "notification": "Pending", "release": null, "createdAt": "2026-11-16T19:46:10", "processedAt": "2026-11-16T19:46:11" }
```

En los dos casos de error del principal, el servicio escribe en la consola el código gRPC y el detalle, por ejemplo `Error al llamar al principal por gRPC: Unauthenticated - Clave interna inválida.`

##### Consultar pagos

| Endpoint | Devuelve |
|---|---|
| `GET /payments/{attemptId}` | Un intento. `404 not_found` si no existe o es de otro usuario: no se distingue un caso del otro |
| `GET /reservations/{reservationId}/payments` | Los intentos del usuario del token sobre esa reserva, del más nuevo al más viejo. Si no tiene ninguno responde `200` con `[]`, también si la reserva no existe o es de otro usuario |

Los dos piden el token (`401` sin él) y leen solo las tablas de pagos: no consultan reservas ni usuarios del principal. Todas las respuestas de pagos, incluidas las de `POST /payments` y `POST …/process`, usan este formato:

| Campo | Contenido |
|---|---|
| `attemptId`, `reservationId`, `requestKey` | Identificadores del intento |
| `state` | Resultado del pago: `Pending`, `Accredited`, `Sold` (acreditado y con la venta registrada en el principal), `Rejected` o `AuthorizationDenied` |
| `processing` | `NotRequested` (nunca se pidió procesarlo), `InProgress` (se eligió el `outcome` pero falta el resultado; la recuperación lo termina) o `Completed` |
| `authorizedAmount` | Importe autorizado por el principal, o `null` si no hubo autorización |
| `denialCode` | Motivo de `AuthorizationDenied`, o `null` |
| `notification` | Solo para un pago acreditado: `Pending` (falta avisarle al principal), `Delivered` (el principal registró la venta) o `Failed` (el principal rechazó el aviso y no se reintenta). `null` en los demás estados |
| `release` | Solo para un pago rechazado: `Pending` (falta liberar el intento en el principal) o `Completed`. `null` en los demás estados |
| `createdAt` | Fecha en que se creó el intento |
| `processedAt` | Fecha del resultado final, o `null` mientras no lo tenga |

Así, un pago acreditado cuyo aviso al principal todavía no salió se ve como `"state": "Accredited", "notification": "Pending"`: está acreditado, pero la venta todavía no está confirmada. Cuando el principal registra la venta pasa a `"state": "Sold", "notification": "Delivered"`.

`notification` y `release` se calculan con `PendingPaymentActions`: mientras la fila existe, la acción está `Pending`. Cuando el principal confirma la liberación, la fila se borra y `release` pasa a `Completed`. Cuando confirma la venta, en la misma transacción se borra la fila y el intento pasa a `Sold`, así que `Delivered` sale del estado. Un intento `Accredited` sin fila es un aviso que el principal rechazó: `Failed`. Por eso no se guarda la fecha de la entrega ni de la liberación, solo la del resultado.

**Acciones pendientes.** `PendingPaymentActions` guarda una fila por intento con la acción que falta hacer: `0` (webhook de acreditación al principal) o `1` (liberación del intento en el principal). Se escribe en la misma transacción que el estado final, así que no puede quedar un resultado sin su acción. Las liberaciones las envía la [recuperación de pendientes](#servidor-de-pagos-recuperación-de-pendientes) y los avisos de acreditación, el [webhook de acreditación](#servidor-de-pagos-webhook-de-acreditación).

Para una base existente, aplicar `migrations/009-payment-attempts.sql`, `migrations/011-pending-payment-actions.sql`, `migrations/012-payment-chosen-outcome.sql`, `migrations/013-payment-denial-code.sql`, `migrations/014-payment-processed-at.sql` y `migrations/015-webhook-retry.sql` (ver [Aplicar migraciones](#aplicar-migraciones)).

#### Servidor de pagos: recuperación de pendientes

El servicio de pagos corre dos tareas en segundo plano. Las dos empiezan 5 segundos después de arrancar y se repiten mientras el servicio esté encendido, así que también retoman lo que quedó pendiente por un reinicio o por una caída del principal.

| Tarea | Cada | Qué busca | Qué hace |
|---|---|---|---|
| Intentos pendientes | 30 s | Intentos `Pending` con un `outcome` ya elegido: se pidió procesarlos, pero no llegó a guardarse el resultado | Vuelve a pedir la autorización al principal con el mismo `attemptId` y guarda el resultado igual que `POST /payments/{attemptId}/process` |
| Liberaciones pendientes | 15 s | Filas `1` de `PendingPaymentActions` | Llama a `ReleaseAttempt` en el principal y, cuando confirma la liberación, borra la fila |

Las dos tareas usan la misma lógica que el endpoint (`Edison.Payments/Processing/PaymentProcessor.cs`), así que un intento recuperado termina en el mismo estado que si se hubiera procesado sin cortes:

- **Mismo intento, un solo resultado.** El principal registra la autorización por `attemptId`: si ya la había dado antes de la caída, responde con el mismo importe y no autoriza dos veces. El estado final se guarda con `SELECT … FOR UPDATE` y solo si el intento sigue `Pending`, así que un intento que ya tiene resultado no se recalcula ni se vuelve a simular.
- **Se usa el `outcome` guardado.** La recuperación aplica el `outcome` que eligió el usuario, no uno nuevo.
- **Los intentos sin `outcome` no se tocan.** Un intento creado con `POST /payments` y nunca procesado queda `Pending` hasta que el usuario lo procese.
- **Nada se borra por error.** Si el principal no responde, el intento o la liberación siguen pendientes y se reintentan en el próximo ciclo. Una liberación se borra solo cuando el principal responde que liberó el intento, aunque ya estuviera liberado. Si responde que no lo liberó (`AttemptNotFound`, `WrongAttempt` o `AlreadySold`), la fila se conserva y se registra una advertencia.
- **No hay liberación por antigüedad.** Un intento pendiente nunca se libera ni se rechaza por el tiempo que lleva esperando.
- **Apagado limpio.** Al detener el servicio (`Ctrl+C` o `docker stop`), las tareas cortan la llamada en curso y terminan; lo que no se completó sigue pendiente en MySQL para el próximo arranque.

Mensajes en la consola:

```text
info: Edison.Payments.Recovery.PendingAttemptsRecoveryService[0]
      Intento 3347d2ff-cfcc-4039-9bda-fce14ebf6ef5 retomado: Accredited.
warn: Edison.Payments.Recovery.PendingReleasesService[0]
      No se pudo liberar el intento 4e2cb433-958d-493c-9af4-120bb44da6d3: Unavailable - Error connecting to subchannel. Se reintenta en el próximo ciclo.
info: Edison.Payments.Recovery.PendingReleasesService[0]
      Intento 4e2cb433-958d-493c-9af4-120bb44da6d3 liberado en el principal.
```

#### Servidor de pagos: webhook de acreditación

Cuando un pago queda `Accredited`, el servicio de pagos le avisa al principal con un `POST` a `EDISON_WEBHOOK_URL` (`/webhook/acreditacion` del principal), con el header `x-internal-key` y el cuerpo:

```json
{ "paymentId": "e8cdc302-eb43-4cd5-8b08-f3558b707d32", "reservationId": "93c2f40e-174a-474e-92a5-8222c80e9229", "amount": 28000, "soldAt": "2026-11-16T19:46:11" }
```

`paymentId` es el `attemptId`, `amount` el importe autorizado y `soldAt` la fecha en que se guardó la acreditación. El principal registra la venta y pasa la reserva a `Sold`. Si recibe dos veces el mismo aviso responde lo mismo y no registra otra venta, así que reenviarlo no tiene riesgo.

Los avisos salen de una tarea en segundo plano (`Edison.Payments/Recovery/WebhookNotificationService.cs`) que empieza 5 segundos después de arrancar y cada 10 segundos envía las filas `0` de `PendingPaymentActions` que ya llegaron a su `NextAttemptAt`. Como lee de MySQL, también envía lo que quedó pendiente por un reinicio o una caída del principal.

| Respuesta del principal | Qué hace |
|---|---|
| `2xx` | En una transacción, pasa el intento a `Sold` y borra la fila. `notification` queda `Delivered` |
| `5xx`, `401`, error de red o más de 30 s sin respuesta | Suma 1 a `Attempts` y fija `NextAttemptAt` con espera exponencial: 5 s, 10 s, 20 s… hasta `EDISON_WEBHOOK_RETARDO_MAX_SEGUNDOS`. `401` se reintenta porque es un error de configuración de `EDISON_CLAVE_INTERNA`: el aviso sale cuando se corrige |
| Otro `4xx` (por ejemplo `422` si el importe no coincide o `409` si la reserva se vendió con otro pago) | Registra el error en la consola y borra la fila sin cambiar el estado. El intento queda `Accredited` y `notification` pasa a `Failed` |

| Variable | Valor por defecto | Uso |
|---|---|---|
| `EDISON_WEBHOOK_URL` | Requerida | URL del webhook del principal. En Docker Compose, `http://server:5001/webhook/acreditacion` |
| `EDISON_WEBHOOK_HABILITADO` | `true` | Con `false` no se envían avisos y los intentos acreditados quedan con `notification: "Pending"`. Se lee al arrancar: cambiarla requiere reiniciar el servicio |
| `EDISON_WEBHOOK_RETARDO_MAX_SEGUNDOS` | `300` | Tope de la espera entre reintentos |

Mensajes en la consola:

```text
info: Edison.Payments.Recovery.WebhookNotificationService[0]
      Acreditación confirmada para intento e8cdc302-eb43-4cd5-8b08-f3558b707d32.
warn: Edison.Payments.Recovery.WebhookNotificationService[0]
      Fallo temporal en webhook para intento e8cdc302-eb43-4cd5-8b08-f3558b707d32 (503). Reintento en 10s.
```

#### Servidor principal: catálogo en tiempo real por WebSocket

El principal expone `ws://localhost:5001/ws/catalog` en el mismo puerto que la API REST (`EDISON_PUERTO_REST`). Por esa conexión envía cada cambio de precio o disponibilidad en cuanto se confirma en la base, sin que el cliente vuelva a pedir `GET /catalog`. Incluye los cambios hechos por TCP: alta, modificación y baja de modelos, reservas, cancelaciones y rechazos automáticos.

**Conexión.** El handshake es un `GET` HTTP con `Upgrade: websocket` y el mismo header que la API REST:

```
Authorization: Bearer <token de POST /auth/login>
```

| Caso | Respuesta |
|---|---|
| Token ausente, inválido o vencido | `401` con `{"code":"unauthorized",...}`, sin cambiar de protocolo |
| Pedido HTTP común, sin `Upgrade` | `400` con `{"code":"websocket_required",...}` |
| Handshake correcto | `101 Switching Protocols` |

El token se valida solo en el handshake: una conexión abierta sigue activa aunque el token venza después.

**Suscripción.** Después de conectar, el cliente envía un mensaje de texto:

```json
{"type":"subscribe"}
```

El servidor responde con el estado actual de todos los modelos, también los dados de baja (`isActive: false`):

```json
{"type":"snapshot","items":[{"modelName":"BYD Dolphin","price":28000,"availableUnits":4,"isActive":true,"version":1}]}
```

A partir de ahí envía un mensaje por cada cambio:

```json
{"type":"catalogChanged","modelName":"BYD Dolphin","price":28423,"availableUnits":3,"isActive":true,"version":3}
```

`availableUnits` es `Stock - ReservedUnits` y `version` es `Vehiculos.Version`, que aumenta con cada cambio de precio, stock, baja, reactivación o unidades reservadas. `GET /catalog` devuelve el mismo `version` por modelo.

Enviar `subscribe` otra vez devuelve un `snapshot` nuevo. Cualquier otro mensaje recibe `{"type":"error","code":"invalid_message",...}` y la conexión sigue abierta.

**Regla del cliente.** Un mensaje, o un ítem de un `snapshot` o de `GET /catalog`, se aplica solo si su `version` es mayor que la última conocida para ese `modelName`; si no, se descarta. Cada mensaje trae el estado completo del modelo, así que no hace falta haber recibido los anteriores. Dos cambios casi simultáneos pueden llegar en otro orden y el `snapshot` puede llegar después de un cambio más nuevo: con esta regla un valor anterior nunca reemplaza a uno posterior.

**Reconexión.** El servidor no guarda mensajes para clientes desconectados. Al reconectar, el cliente envía `subscribe` y aplica el `snapshot` con la regla anterior; así recupera los valores actuales de lo que cambió mientras estuvo desconectado.

**Cierre.**

| Código | Motivo |
|---|---|
| `1000` | Respuesta al cierre iniciado por el cliente |
| `1003` | El cliente envió un mensaje binario |
| `1009` | El cliente envió un mensaje de más de 4096 bytes |
| `1006` | Lo informa la API del cliente cuando no hubo handshake de cierre: apagado del servidor o cliente demasiado lento |

**Aislamiento entre conexiones y TCP.** La operación que origina el cambio solo deja el mensaje en una cola en memoria por conexión y no espera el envío. Una tarea por conexión toma los mensajes de su cola y los envía de a uno, porque un WebSocket admite un solo envío a la vez. Un cliente lento o caído no demora las operaciones TCP ni a las otras conexiones; si acumula 256 mensajes pendientes, el servidor aborta esa conexión y el cliente se resincroniza al reconectar. Cada 30 segundos el servidor envía una trama de keep-alive para detectar conexiones caídas.

**Prueba con Postman.** Crear dos requests de tipo WebSocket a `ws://localhost:5001/ws/catalog` con el header `Authorization`, conectar y enviar `{"type":"subscribe"}` en cada una. Modificar un precio y reservar una unidad desde el cliente TCP: las dos reciben `catalogChanged`. Desconectar una, hacer otra reserva, reconectar y enviar `subscribe`: el `snapshot` trae la disponibilidad y la versión actuales, y la otra conexión siguió recibiendo los cambios. El procedimiento completo, con el resultado esperado de cada paso, está en [`postman/websocket.md`](postman/websocket.md).

Para una base existente, aplicar `migrations/010-catalog-version.sql` (ver [Aplicar migraciones](#aplicar-migraciones)).

#### Cliente de pagos

`Edison.PaymentsClient` es el módulo Cliente Web de Pagos (CWP1 a CWP4). Es una consola: los docentes aclararon que no hace falta una página web, pero sí un proyecto propio para este cliente. Usa el REST y el WebSocket del principal y el REST del servidor de pagos; no accede a MySQL ni a RabbitMQ.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `EDISON_PRINCIPAL_URL` | URL REST del servidor principal. El WebSocket del catálogo se arma con la misma dirección (`ws://.../ws/catalog`) | `http://localhost:5001` |
| `EDISON_PAGOS_URL` | URL REST del servidor de pagos | `http://localhost:5004` |

Docker Compose usa `payments-client.env.variables` (+ `payments-client.env`), que apunta a `http://server:5001` y `http://payments:5004`. Con el principal y pagos levantados:

```bash
docker compose run --rm --build payments-client
```

Desde el host, sin Docker, toma los valores por defecto:

```bash
dotnet run --project Edison.PaymentsClient
```

**Iniciar sesión y cerrar sesión (CWP1).** El login llama a `POST /auth/login` con los mismos usuarios de los obligatorios 1 y 2 (por ejemplo `demo1` / `demo1234`). El JWT queda solo en la memoria del cliente y viaja en el header `Authorization: Bearer` de cada pedido, al principal y a pagos. Cerrar sesión descarta el token; el servidor no guarda sesiones, así que no hay nada que avisarle. Si el token vence (`EDISON_JWT_DURACION_MINUTOS`), el servidor responde `401`, el cliente descarta el token y vuelve al menú de inicio de sesión.

**1. Catálogo en vivo (CWP2 y CWP3).** Abre un WebSocket a `/ws/catalog` con el JWT en el handshake, envía `subscribe` y muestra el `snapshot`: nombre, precio y unidades disponibles de los modelos activos. Después redibuja la tabla con cada `catalogChanged`, sin volver a pedir el catálogo: un cambio de precio o de stock hecho desde el cliente TCP aparece solo. Abajo de la tabla muestra los últimos 5 cambios recibidos, con la hora y qué cambió (por ejemplo `BYD Dolphin: precio $ 32.000 → $ 33.000`, `disponibles 1 → 0` o `dado de baja`). Aplica un dato solo si su `version` es mayor que la conocida para ese modelo; la pantalla cuenta los aplicados y los descartados. La escucha corre en una `Task` mientras la consola espera el Enter. Al volver al menú, el cliente envía `close` con `1000` y espera el `close` del servidor. Si el servidor corta la conexión, la pantalla lo avisa.

**2. Pagar una reserva (CWP4).** Lista solo las reservas propias que se pueden pagar: las confirmadas (`GET /reservations/me`) que no tienen un pago acreditado (`GET /reservations/{id}/payments`). Si hay reservas todavía sin confirmar, lo avisa. Al elegir una:

1. Pide el pago con `POST /payments` y una `requestKey` nueva. Si la reserva ya tiene un pago sin procesar, usa ese en lugar de crear otro.
2. Pregunta el resultado simulado: acreditar, rechazar o dejarlo sin procesar para después.
3. Lo procesa con `POST /payments/{attemptId}/process` y muestra cómo quedó. El importe es el precio reservado, no el del catálogo.

Si un pedido falla por red o por tiempo de espera, no se sabe si llegó: el cliente ofrece repetirlo con los mismos datos, y con la misma `requestKey` el servidor de pagos devuelve el intento ya creado en vez de crear otro. El filtro de la lista es solo para mostrar opciones útiles: las reglas las valida el backend, y si deniega la autorización el cliente muestra el motivo.

**3. Mis pagos (CWP4).** Una tabla con todos los pagos de todas las reservas propias, del más nuevo al más viejo: fecha, modelo, estado, importe y detalle (motivo de rechazo de la autorización, aviso al principal o liberación de la reserva). Como pagos consulta por reserva, el cliente pide `GET /reservations/{id}/payments` por cada reserva de `GET /reservations/me`.

#### Colección Postman

Los endpoints REST del servidor principal y del servidor de pagos también se prueban con la colección de la carpeta `postman/`, en formato v3 de Postman. Cómo abrirla y ejecutarla, la autenticación y los escenarios están en [`postman/README.md`](postman/README.md). La prueba por WebSocket, que el Postman CLI no ejecuta, está en [`postman/websocket.md`](postman/websocket.md).

#### Servidor de comprobantes de venta

El servidor de comprobantes (`Edison.Receipts`) es un worker de consola sin menú. Consume `comprobantes.ventas` con `EventConsumer` y, por cada `venta.registrada`, escribe `venta-{saleId}.txt` en una carpeta configurable. No tiene base de datos ni consulta al principal: todos los datos salen del evento, que ya trae el modelo, la descripción y el importe del momento de la venta. Por eso modificar o dar de baja el vehículo después no cambia el comprobante.

| Variable | Uso | Valor por defecto |
|---|---|---|
| `EDISON_CARPETA_COMPROBANTES_VENTAS` | Carpeta donde se escriben los comprobantes | `Comprobantes/Ventas` (relativa a la carpeta desde la que se ejecuta) |
| `EDISON_DEMORA_COMPROBANTE_SEGUNDOS` | Espera antes de generar cada comprobante, para observar el reparto entre instancias | `0` |
| `EDISON_COMPROBANTE_WEBHOOK_URL` | URL http o https a la que se avisa cada comprobante generado (ver [Notificación externa](#notificación-externa-de-comprobantes)). Vacía: no se avisa | vacía |
| `RABBITMQ_HOST`, `RABBITMQ_PORT` | Broker | `localhost`, `5672` |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | Credenciales del broker | **requeridas** |

Para ejecutarlo desde el código, con RabbitMQ levantado por Docker Compose:

```bash
RABBITMQ_USER=edison RABBITMQ_PASSWORD=edison_dev dotnet run --project Edison.Receipts
```

Se cierra con Ctrl+C: deja de recibir mensajes y el que se estaba procesando queda sin `ack`, así que el broker lo vuelve a entregar.

**Varias instancias con Docker.** El servicio `receipts` no tiene `container_name` ni puertos publicados, así que se puede escalar. Todas las instancias consumen la misma cola, `comprobantes.ventas` (competing consumers), y RabbitMQ entrega cada venta a una sola. Con `prefetch` 1, el broker no le da otra venta a una instancia hasta que confirma la anterior, así que el trabajo va a la que esté libre. Todas montan la misma carpeta del host: `./Comprobantes/Ventas` → `/app/comprobantes-ventas`.

```bash
docker compose up -d --wait rabbitmq
docker compose up -d --build receipts              # una instancia
docker compose up -d --scale receipts=2 receipts   # dos instancias
docker compose logs -f receipts
```

Cada línea del log empieza con el identificador de la instancia, `[{id del contenedor}-{pid}]`. La conexión aparece con ese mismo identificador en la consola de RabbitMQ (`edison-comprobantes-...`).

Para que el reparto se note, crear `receipts.env` con una demora y volver a ejecutar el comando de escalado, que recrea las instancias con el valor nuevo:

```
EDISON_DEMORA_COMPROBANTE_SEGUNDOS=5
```

Prueba de caída: con ventas en curso, matar una instancia con `docker kill` (los nombres salen de `docker compose ps receipts`). La venta que estaba procesando queda sin `ack`; al cerrarse la conexión, RabbitMQ la devuelve a la cola y la genera otra instancia. Al terminar hay un comprobante por venta. Para volver a una sola instancia: `docker compose up -d --scale receipts=1 receipts`.

**Contenido.** El texto se genera siempre igual para la misma venta: saltos de línea `\n`, números sin formato de cultura y la fecha con la zona horaria que trae el evento, no la del equipo que lo escribe. Así dos instancias, aunque corran en sistemas o zonas distintas, producen exactamente los mismos bytes.

```
Comprobante de venta
Venta: 9a3fded1-b82a-40e9-af74-f2f79d1fb50a
Fecha de venta: 2026-11-15 10:30:00 -03:00
Comprador: ana
Vehículo: Edison X
Descripción: Sedán eléctrico
Importe: 25000
Reserva: 9cc89561-182b-496d-94bc-1876d19ca343
Pago: b20572d1-8219-4a5d-bc56-22feeb814c3d
```

**Por qué la escritura es idempotente.** La entrega es al menos una vez (outbox del principal y `ack` manual), así que una misma venta puede llegar más de una vez. Además, varias instancias consumen la misma cola y escriben en la misma carpeta. El archivo definitivo funciona como registro de venta procesada: al menos una vez más idempotencia da un comprobante por venta.

**Escritura.**

1. Si `venta-{saleId}.txt` ya existe, se compara con el contenido esperado (ver el paso 4).
2. Se escribe un temporal único por intento, `.venta-{saleId}.{guid}.tmp`, en la misma carpeta, y se baja a disco.
3. Se publica el definitivo en un solo paso y **sin sobrescribir**: en Linux y macOS con `link()` del sistema, que falla si el archivo ya existe; en Windows con `File.Move` sin reemplazo. No se usa `File.Move` en Linux y macOS porque ahí comprueba si el destino existe y después renombra, y dos instancias pueden publicar a la vez. Después se borra el temporal.
4. Si el definitivo ya existía (reentrega, u otra instancia lo publicó primero), se compara byte a byte con el esperado.

| Situación | Resultado | Respuesta al broker |
|---|---|---|
| Venta nueva | Se crea el comprobante | `ack` |
| El comprobante ya existe con el mismo contenido | No se toca. La consola indica que el evento es repetido | `ack` |
| El comprobante ya existe con otro contenido | No se toca. Se informa el conflicto | `nack`: se reintenta y, al superar el límite de entregas, pasa a `comprobantes.ventas.dlq` |
| No se puede escribir (permisos, disco lleno, carpeta de solo lectura) | No queda ningún definitivo | `nack`, igual que el caso anterior |

Si el proceso muere durante la escritura, el definitivo no existe todavía (solo se publica completo), así que la reentrega lo genera normalmente. Puede quedar un `.tmp` huérfano: no afecta a otras ventas y se puede borrar a mano. El servicio no los borra al arrancar porque podría eliminar el temporal en curso de otra instancia.

**Fallas de disco y DLQ.** El `nack` reencola el mensaje de inmediato, así que con el disco inaccesible las 6 entregas se agotan enseguida y el mensaje pasa a la DLQ. A diferencia de estadísticas, el servicio no se detiene: no guarda estado en memoria que pueda quedar desincronizado, y cada venta se escribe por separado. Una vez corregida la carpeta, el mensaje se reprocesa como indica [Consumo de eventos](#consumo-de-eventos).

**Requisito de la carpeta.** En Linux y macOS, el filesystem tiene que soportar hard links. APFS y los bind mounts de Docker Desktop los soportan. Si no los soportara, la publicación falla y el mensaje va a la DLQ: nunca se sobrescribe un comprobante en silencio.

##### Notificación externa de comprobantes

Es opcional y no forma parte del webhook de acreditación de pagos. Si `EDISON_COMPROBANTE_WEBHOOK_URL` tiene una URL, el worker hace un `POST` con JSON a esa dirección por cada comprobante, **después** de que el TXT definitivo quedó guardado. Si la variable está vacía, el worker funciona igual que sin esta opción. Al arrancar, el log indica si está activada y a qué host avisa; la URL completa no se muestra, porque en Discord incluye el token del webhook.

```json
{ "content": "Comprobante de la venta 9a3fded1-b82a-40e9-af74-f2f79d1fb50a generado: venta-9a3fded1-b82a-40e9-af74-f2f79d1fb50a.txt", "saleId": "9a3fded1-b82a-40e9-af74-f2f79d1fb50a", "eventId": "5d0c…", "fileName": "venta-9a3fded1-b82a-40e9-af74-f2f79d1fb50a.txt", "repeated": false }
```

`content` es el texto que muestra Discord. Los demás campos los ignora Discord, pero llegan completos a otros destinos como webhook.site. `repeated` es `true` cuando el TXT ya existía, es decir, cuando la venta llegó más de una vez.

Para probarlo, crear `receipts.env` con la URL y recrear el servicio:

```
EDISON_COMPROBANTE_WEBHOOK_URL=https://webhook.site/<id>
```

```bash
docker compose up -d --force-recreate receipts
```

**Si el destino falla.** Se hace un solo intento, con 10 segundos de espera como máximo. Si el destino no responde, no se puede conectar o devuelve un código de error, el fallo queda en el log (`No se pudo notificar…` o `… rechazó la notificación…`) y la venta se confirma igual (`ack`). El TXT se conserva, no se vuelve a generar y la notificación no se reintenta. Que el destino esté caído nunca frena ni manda a la DLQ la generación de comprobantes.

**Notificaciones repetidas.** También se avisa cuando la venta llega repetida y el TXT ya existía. Así, si el worker se cae entre guardar el archivo y avisar, la reentrega completa el aviso. A cambio, el destino puede recibir más de un aviso de la misma venta: se reconocen por el `saleId` y por `repeated: true`. La notificación no es exactamente una vez.

### Imágenes por componente

Todas las imágenes se compilan desde el código fuente con la raíz de la solución como contexto, así incluyen los proyectos compartidos (`Edison.Common`, `Edison.Messaging`) y los `.proto` de `protos/`. La carpeta `publish/` está en `.dockerignore`: nunca se copia un publish anterior.

| Componente | Dockerfile | Imagen final | Variables | Datos |
|---|---|---|---|---|
| Principal | `Edison.Server/Dockerfile` | `aspnet:8.0` (multi-stage) | `server.env.variables` | MySQL, `./Imagenes`, `./Comprobantes` |
| Cliente | `Edison.Client/Dockerfile` | `sdk:8.0` | `client.env.variables` | `./imgs`, `./Descargas` |
| Estadísticas | `Edison.Statistics/Dockerfile` | `aspnet:8.0` (multi-stage) | `statistics.env.variables` | Volumen `statistics-data` (`/app/datos/estadisticas.json`) |
| Pagos | `Edison.Payments/Dockerfile` | `aspnet:8.0` (multi-stage) | `payments.env.variables` | MySQL, tablas `PaymentAttempts` y `PendingPaymentActions` |
| Administrativo | `Edison.AdminClient/Dockerfile` | `runtime:8.0` (multi-stage) | `admin.env.variables` | — |
| Cliente de pagos | `Edison.PaymentsClient/Dockerfile` | `runtime:8.0` (multi-stage) | `payments-client.env.variables` | — |
| Comprobantes de venta | `Edison.Receipts/Dockerfile` | `runtime:8.0` (multi-stage) | `receipts.env.variables` | `./Comprobantes/Ventas` |

Hosts, puertos y claves salen de los archivos de variables; ninguna imagen tiene direcciones fijas. Estadísticas y pagos usan `aspnet` porque exponen gRPC y REST con ASP.NET Core; el administrativo, el cliente de pagos y el servidor de comprobantes son consolas y les alcanza con `runtime`.

#### Con Docker Compose

```bash
docker compose up -d --wait mysql rabbitmq
docker compose up -d --build server statistics payments
docker compose run --rm --build admin
docker compose run --rm --build payments-client
```

El administrativo y el cliente de pagos son interactivos: `docker compose run` les asigna una terminal (los servicios tienen `stdin_open` y `tty`). Se cierra desde su menú y `--rm` borra el contenedor al salir.

Recrear los servicios no borra sus datos: el JSON de estadísticas queda en el volumen `statistics-data` y los intentos de pago en MySQL (volumen `mysql-data`). Por ejemplo, después de cambiar una variable:

```bash
docker compose up -d --force-recreate statistics payments
```

Solo `docker compose down -v` borra los volúmenes.

#### Sin Docker Compose

```bash
docker build -t edison-server -f Edison.Server/Dockerfile .
docker build -t edison-client -f Edison.Client/Dockerfile .
docker build -t edison-statistics -f Edison.Statistics/Dockerfile .
docker build -t edison-payments -f Edison.Payments/Dockerfile .
docker build -t edison-admin -f Edison.AdminClient/Dockerfile .
docker build -t edison-receipts -f Edison.Receipts/Dockerfile .
```

MySQL y RabbitMQ tienen que estar levantados (`docker compose up -d mysql rabbitmq`) y cada contenedor debe unirse a su red. La red se llama `<carpeta>_default`, según el nombre de la carpeta de la solución; se puede consultar con `docker network ls`. Los archivos de variables usan los nombres de servicio del compose (`server`, `statistics`, `mysql`, `rabbitmq`), así que cada contenedor se agrega a la red con ese nombre mediante `--network-alias`:

```powershell
docker run -it --env-file server.env.variables --network 230353_329136_338885_default --network-alias server -v "${PWD}/Imagenes:/app/imagenes" -v "${PWD}/Comprobantes:/app/comprobantes" -p 5000:5000 -p 5001:5001 -p 5002:5002 edison-server
docker run -d --env-file statistics.env.variables --network 230353_329136_338885_default --network-alias statistics -v 230353_329136_338885_statistics-data:/app/datos -p 5003:5003 edison-statistics
docker run -d --env-file payments.env.variables --network 230353_329136_338885_default --network-alias payments -p 5004:5004 edison-payments
docker run -it --rm --env-file admin.env.variables --network 230353_329136_338885_default edison-admin
docker run -d --env-file receipts.env.variables --network 230353_329136_338885_default -v "${PWD}/Comprobantes/Ventas:/app/comprobantes-ventas" edison-receipts
```

Cada `docker run` del servidor de comprobantes agrega una instancia más que consume de la misma cola.

Para cambiar un endpoint sin tocar los archivos, se agrega `-e VARIABLE=valor`, que tiene prioridad sobre `--env-file`. Por ejemplo, un administrativo contra otro servidor de estadísticas:

```powershell
docker run -it --rm --env-file admin.env.variables -e EDISON_ESTADISTICAS_GRPC=http://otro-host:5003 edison-admin
```
