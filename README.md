# EDISON - Distributed Electric Vehicle Reservation System

[![Build](https://github.com/miguelpanfilo/Edison/actions/workflows/build.yml/badge.svg)](https://github.com/miguelpanfilo/Edison/actions/workflows/build.yml)

**English** · [Español](README.es.md)

Distributed system for **reserving and selling electric vehicles**: a model catalog with images, reservations that confirm automatically, payments, sale receipts and live statistics. It is made of seven applications that communicate over **TCP sockets with a custom protocol, REST, gRPC, WebSocket, webhooks and RabbitMQ**.

> Course project for **Networks Programming** (*Programación de Redes*) - Universidad ORT Uruguay (B.S. in Information Systems).
> Developed as a team by **Miguel Panfilo**, [@facundoguti](https://github.com/facundoguti) and Esteban Moroy

---

## Features

- **Users and sessions:** sign up, login and logout over TCP, and **JWT** login for the REST APIs.
- **Vehicle catalog:** create, update, delete, filtered search and **image upload and download** in blocks over the same socket.
- **Reservations:** each reservation starts as pending and is confirmed or rejected automatically after a configurable time. A receipt is written when it is confirmed.
- **Payments:** the payments client starts and processes payments on its reservations. Accreditation reaches the main server through an **idempotent webhook** with exponential backoff retries.
- **Sale receipts:** a separate service writes them from sale events and can be scaled to several instances.
- **Live statistics:** sales, reservations and catalog figures built from events. The admin client watches a model's statistics update in real time with **gRPC server streaming**.
- **Live catalog:** catalog changes are pushed to connected clients over **WebSocket**.
- **Activity history** for each user.

## Stack

| Layer | Technologies |
|---|---|
| Backend | **C# / .NET 8** · ASP.NET Core Minimal APIs · `System.Net.Sockets` |
| Communication | **TCP** (custom protocol) · **REST** · **gRPC** / Protocol Buffers · **WebSocket** · Webhooks |
| Messaging | **RabbitMQ 4** · RabbitMQ.Client 7 |
| Persistence | **MySQL 8** · MySqlConnector · schema script and migrations |
| Security | **JWT Bearer** · internal key between services |
| Infrastructure | **Docker** and Docker Compose (multi-stage images, health checks, volumes) |
| Testing | **Postman** collection with automated scenarios (auth, payments, idempotency, WebSocket) |

## Architecture

```mermaid
flowchart LR
    Client["Client"] -- "TCP · custom protocol" --> Server
    PayClient["Payments client"] -- "REST + JWT" --> Payments
    PayClient -- "REST · WebSocket" --> Server
    Admin["Admin client"] -- "gRPC streaming" --> Statistics
    Payments -- "gRPC · webhook" --> Server
    Server["Main server"] -- "outbox" --> MQ{{RabbitMQ}}
    MQ --> Statistics["Statistics"]
    MQ --> Receipts["Receipts"]
    Statistics -- "gRPC snapshot" --> Server
    Server --- DB[(MySQL)]
    Payments["Payments"] --- DB
```

```
Edison.Common         → Shared protocol, codecs, DTOs and event contracts
Edison.Messaging      → Shared RabbitMQ consumer
Edison.Server         → Main server: TCP, REST, WebSocket and gRPC
Edison.Payments       → Payments service (REST)
Edison.Statistics     → Statistics service (RabbitMQ + gRPC)
Edison.Receipts       → Sale receipts service (RabbitMQ)
Edison.Client         → Main console client (TCP)
Edison.PaymentsClient → Payments console client (REST + WebSocket)
Edison.AdminClient    → Admin console client (gRPC)
```

| Concept | Where it is used |
|---|---|
| **Custom protocol over TCP** | 7-byte header (`REQ`/`RES` + command code + 16-bit length) and UTF-8 payload (`Edison.Common/Protocol`) |
| **async/await and concurrency** | Every server handles many clients at once, with `CancellationToken`, graceful shutdown and `SemaphoreSlim` / locks on shared state |
| **Transactional outbox** | Events are stored in MySQL in the same transaction as the change and published to RabbitMQ with publisher confirms (`OutboxPublisher`) |
| **Reliable messaging** | Durable fanout exchanges, quorum queues, a 5-delivery limit and `*.dlq` dead-letter queues (`rabbitmq/definitions.json`) |
| **Competing consumers** | Several `Edison.Receipts` instances consume the same queue |
| **gRPC** | Payments ↔ main server, initial statistics snapshot and streaming to the admin client (`protos/`) |
| **REST + JWT** | The main server issues the token and the payments service validates it. Internal calls use a shared key |

## How to run it

Requirement: [Docker Desktop](https://www.docker.com/) running.

```bash
# 1. Build the images
docker compose build

# 2. Start the servers (MySQL and RabbitMQ start first)
docker compose up -d server payments statistics receipts

# 3. Open each client in its own terminal
docker compose run --rm client
docker compose run --rm payments-client
docker compose run --rm admin
```

- REST API and WebSocket: http://localhost:5001
- Payments API: http://localhost:5004
- RabbitMQ management: http://localhost:15672 (`edison` / `edison_dev`)

To load sample data, create a `server.env` file with `EDISON_CARGAR_DATOS=true` before starting the solution for the first time. Executables for Windows and macOS are in the **[v.3.0.0 release](../../releases/tag/v.3.0.0)** and the full configuration is in the **[setup guide](docs/SETUP.md)** (Spanish).

### Test credentials

| User | Password | Notes |
|---|---|---|
| `demo1` | `demo1234` | Three preloaded reservations |
| `demo2` | `demo1234` | One preloaded reservation |
| `demo3` | `demo1234` | No reservations |

## Screenshots

### Main client (TCP)
Catalog, reservations and image download from the console.

<!-- ![Main client](docs/client.png) -->

### Live statistics
Admin client following a model with gRPC streaming.

<!-- ![Live statistics](docs/statistics.png) -->

### RabbitMQ
Exchanges, event queues and `.dlq` dead-letter queues.

<!-- ![RabbitMQ](docs/rabbitmq.png) -->

---

**Miguel Panfilo** — [LinkedIn](https://www.linkedin.com/in/miguel-panfilo-214aa2127) · [GitHub](https://github.com/miguelpanfilo)
