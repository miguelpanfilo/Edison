# EDISON — Sistema distribuido de reservas de vehículos eléctricos

[![Build](https://github.com/miguelpanfilo/Edison/actions/workflows/build.yml/badge.svg)](https://github.com/miguelpanfilo/Edison/actions/workflows/build.yml)

[English](README.md) · **Español**

Sistema distribuido para **reservar y vender vehículos eléctricos**: catálogo de modelos con imágenes, reservas que se confirman automáticamente, pagos, comprobantes de venta y estadísticas en vivo. Son siete aplicaciones que se comunican por **sockets TCP con protocolo propio, REST, gRPC, WebSocket, webhooks y RabbitMQ**.

> Proyecto obligatorio de **Programación de Redes** — Universidad ORT Uruguay (Licenciatura en Sistemas).
> Desarrollado en equipo por **Miguel Panfilo**, [@facundoguti](https://github.com/facundoguti) y Esteban Moroy

---

## Funcionalidades

- **Usuarios y sesiones:** registro, login y logout por TCP, y login con **JWT** para las APIs REST.
- **Catálogo de vehículos:** alta, modificación, baja, búsqueda con filtros y **subida y descarga de imágenes** en bloques por el mismo socket.
- **Reservas:** cada reserva queda pendiente y se confirma o rechaza sola después de un tiempo configurable. Al confirmarse se genera un comprobante.
- **Pagos:** el cliente de pagos inicia y procesa pagos sobre sus reservas. La acreditación llega al servidor principal por un **webhook idempotente** con reintentos y backoff exponencial.
- **Comprobantes de venta:** un servicio aparte los genera a partir de los eventos de venta y se puede escalar a varias instancias.
- **Estadísticas en vivo:** ventas, reservas y catálogo calculados a partir de eventos. El cliente admin ve las de un modelo actualizarse en tiempo real con **gRPC server streaming**.
- **Catálogo en vivo:** los cambios del catálogo llegan por **WebSocket** a los clientes conectados.
- **Historial** de actividad de cada usuario.

## Stack

| Capa | Tecnologías |
|---|---|
| Backend | **C# / .NET 8** · ASP.NET Core Minimal APIs · `System.Net.Sockets` |
| Comunicación | **TCP** (protocolo propio) · **REST** · **gRPC** / Protocol Buffers · **WebSocket** · Webhooks |
| Mensajería | **RabbitMQ 4** · RabbitMQ.Client 7 |
| Persistencia | **MySQL 8** · MySqlConnector · script de esquema y migraciones |
| Seguridad | **JWT Bearer** · clave interna entre servicios |
| Infraestructura | **Docker** y Docker Compose (imágenes multi-stage, health checks, volúmenes) |
| Pruebas | Colección de **Postman** con escenarios automatizados (auth, pagos, idempotencia, WebSocket) |

## Arquitectura

```mermaid
flowchart LR
    Client["Cliente"] -- "TCP · protocolo propio" --> Server
    PayClient["Cliente de pagos"] -- "REST + JWT" --> Payments
    PayClient -- "REST · WebSocket" --> Server
    Admin["Cliente admin"] -- "gRPC streaming" --> Statistics
    Payments -- "gRPC · webhook" --> Server
    Server["Servidor principal"] -- "outbox" --> MQ{{RabbitMQ}}
    MQ --> Statistics["Estadísticas"]
    MQ --> Receipts["Comprobantes"]
    Statistics -- "snapshot gRPC" --> Server
    Server --- DB[(MySQL)]
    Payments["Pagos"] --- DB
```

```
Edison.Common         → Protocolo, codecs, DTOs y contratos de eventos compartidos
Edison.Messaging      → Consumidor de RabbitMQ compartido
Edison.Server         → Servidor principal: TCP, REST, WebSocket y gRPC
Edison.Payments       → Servicio de pagos (REST)
Edison.Statistics     → Servicio de estadísticas (RabbitMQ + gRPC)
Edison.Receipts       → Servicio de comprobantes de venta (RabbitMQ)
Edison.Client         → Cliente principal de consola (TCP)
Edison.PaymentsClient → Cliente de pagos de consola (REST + WebSocket)
Edison.AdminClient    → Cliente admin de consola (gRPC)
```

| Concepto | Dónde se usa |
|---|---|
| **Protocolo propio sobre TCP** | Cabecera de 7 bytes (`REQ`/`RES` + código de comando + largo de 16 bits) y datos en UTF-8 (`Edison.Common/Protocol`) |
| **async/await y concurrencia** | Todos los servidores atienden muchos clientes a la vez, con `CancellationToken`, cierre ordenado y `SemaphoreSlim` / locks sobre el estado compartido |
| **Outbox transaccional** | Los eventos se guardan en MySQL en la misma transacción que el cambio y se publican en RabbitMQ con confirmación del broker (`OutboxPublisher`) |
| **Mensajería confiable** | Exchanges fanout durables, colas quorum, límite de 5 entregas y colas de mensajes fallidos `*.dlq` (`rabbitmq/definitions.json`) |
| **Consumidores competidores** | Varias instancias de `Edison.Receipts` consumen la misma cola |
| **gRPC** | Pagos ↔ servidor principal, snapshot inicial de estadísticas y streaming al cliente admin (`protos/`) |
| **REST + JWT** | El servidor principal emite el token y el servicio de pagos lo valida. Las llamadas internas usan una clave compartida |

## Cómo ejecutarlo

Requisito: [Docker Desktop](https://www.docker.com/) corriendo.

```bash
# 1. Compilar las imágenes
docker compose build

# 2. Levantar los servidores (MySQL y RabbitMQ arrancan primero)
docker compose up -d server payments statistics receipts

# 3. Abrir cada cliente en su propia terminal
docker compose run --rm client
docker compose run --rm payments-client
docker compose run --rm admin
```

- API REST y WebSocket: http://localhost:5001
- API de pagos: http://localhost:5004
- Panel de RabbitMQ: http://localhost:15672 (`edison` / `edison_dev`)

Para cargar datos de prueba, crear un archivo `server.env` con `EDISON_CARGAR_DATOS=true` antes de levantar la solución por primera vez. Los ejecutables para Windows y macOS están en la **[release v.3.0.0](../../releases/tag/v.3.0.0)** y la configuración completa en la **[guía de instalación](docs/SETUP.md)**.

### Credenciales de prueba

| Usuario | Contraseña | Notas |
|---|---|---|
| `demo1` | `demo1234` | Con tres reservas precargadas |
| `demo2` | `demo1234` | Con una reserva precargada |
| `demo3` | `demo1234` | Sin reservas |

## Capturas

### Cliente principal (TCP)
Catálogo, reservas y descarga de imágenes desde la consola.

<!-- ![Cliente principal](docs/cliente.png) -->

### Estadísticas en vivo
Cliente admin siguiendo un modelo con gRPC streaming.

<!-- ![Estadísticas en vivo](docs/estadisticas.png) -->

### RabbitMQ
Exchanges, colas de eventos y colas de mensajes fallidos `.dlq`.

<!-- ![RabbitMQ](docs/rabbitmq.png) -->

---

**Miguel Panfilo** — [LinkedIn](https://www.linkedin.com/in/miguel-panfilo-214aa2127) · [GitHub](https://github.com/miguelpanfilo)
