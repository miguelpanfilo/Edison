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

Archivo: `Edison.Server.dll.config` (en la misma carpeta que el ejecutable)

```xml
<appSettings>
  <add key="Puerto"                          value="5000" />
  <add key="CarpetaImagenes"                 value="Imagenes" />
  <add key="TiempoConfirmacionReservaSegundos" value="10" />
  <add key="CargarDatosDePrueba"             value="true" />
</appSettings>
```

| Clave | Descripción | Valor por defecto |
|---|---|---|
| `Puerto` | Puerto TCP en el que escucha el servidor | `5000` |
| `CarpetaImagenes` | Carpeta donde se almacenan las imágenes de los modelos. Puede ser relativa al ejecutable o una ruta absoluta | `Imagenes` |
| `TiempoConfirmacionReservaSegundos` | Segundos que espera el servidor antes de confirmar o rechazar una reserva pendiente | `10` |
| `CargarDatosDePrueba` | Si es `true`, precarga usuarios y vehículos de ejemplo al iniciar | `true` |

### Datos de prueba precargados

Cuando `CargarDatosDePrueba` es `true`, el servidor inicia con:

**Usuarios** (contraseña `demo1234` para todos):
- `demo1`, `demo2`, `demo3`

**Vehículos:**
- BYD Dolphin — $28.000 — Stock: 4
- Tesla Model 3 — $42.000 — Stock: 3
- Renault Kwid E-Tech — $23.000 — Stock: 2

---

## Configuración del cliente

Archivo: `Edison.Client.dll.config` (en la misma carpeta que el ejecutable)

```xml
<appSettings>
  <add key="ServidorIp"    value="127.0.0.1" />
  <add key="ServidorPuerto" value="5000" />
</appSettings>
```

| Clave | Descripción | Valor por defecto |
|---|---|---|
| `ServidorIp` | Dirección IP del servidor al que conectarse | `127.0.0.1` |
| `ServidorPuerto` | Puerto del servidor | `5000` |

Si el servidor corre en otra máquina, cambiar `ServidorIp` por la IP correspondiente.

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
