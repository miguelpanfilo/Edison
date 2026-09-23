# Plan de pruebas manuales — Obligatorio 1 Edison

Última actualización: 2026-09-23. Entrega: 2026-09-28, 21:00.

## Preparación

1. Compilar la solución completa en Release: `dotnet build Edison.sln -c Release`.
2. En `Edison.Server/App.config`, usar `CargarDatosDePrueba=true`, un puerto libre y `TiempoConfirmacionReservaSegundos=10` (o anotar el valor elegido).
3. Iniciar el servidor y tres clientes, preferentemente en equipos distintos. Configurar `ServidorIp` y `ServidorPuerto` en el archivo de configuración desplegado de cada cliente.
4. Usuarios precargados: `demo1`, `demo2`, `demo3`; contraseña de prueba: `demo1234`. Modelos: `BYD Dolphin` (4 unidades), `Tesla Model 3` (3) y `Renault Kwid E-Tech` (2).
5. Los datos viven en memoria: reiniciar el servidor restaura el estado inicial. Registrar fecha, equipo, versión/commit, resultado y evidencia para cada fila antes de marcarla como probada.
6. La prueba automática local de concurrencia se repite con `dotnet run --project tests/IntegrationSmoke/IntegrationSmoke.csproj`. Requiere permiso para abrir un puerto TCP local.

## Casos funcionales de la letra

| Caso | Acción y resultado esperado | Estado | Fecha / responsable / evidencia |
| --- | --- | --- | --- |
| CR1 | Registrar usuario único, rechazar duplicado; iniciar y cerrar sesión. | Pendiente | — |
| CR2 | Usuario autenticado crea modelo con campos válidos e imagen opcional. | Pendiente | — |
| CR3 | Creador modifica modelo con unidades disponibles; otro usuario no puede; stock no baja de reservas. | Pendiente | — |
| CR4 / SR3 | Creador borra modelo sin reservas activas y se elimina su imagen; con reserva activa se rechaza. | Pendiente | — |
| CR5 | Solicitar reserva, ver Pendiente y, tras el tiempo configurado, Confirmada o Rechazada según stock al procesar. | Pendiente | — |
| CR6 | Cancelar Pendiente y Confirmada; verificar unidad liberada. Rechazada no se puede cancelar. | Pendiente | — |
| CR7 | Listar disponibles y filtrar por al menos tres criterios. | Pendiente | — |
| CR8 | Consultar detalle, stock disponible y reservado; descargar imagen si existe. | Pendiente | — |
| CR9 | Ver solo reservas propias con modelo, creación, estado y última actualización. | Pendiente | — |
| CR10 | Ver historial propio de login, altas, bajas, modificaciones y reservas. | Pendiente | — |

## Concurrencia, robustez y entrega

| Caso | Acción y resultado esperado | Estado | Fecha / responsable / evidencia |
| --- | --- | --- | --- |
| SR1 | Servidor soporta los casos CR1 a CR10 de la aplicación cliente. | Pendiente | — |
| Precarga | Arrancar con `CargarDatosDePrueba=true`: tres usuarios y tres modelos disponibles sin registro manual. | Automático OK; manual pendiente | 2026-09-23 · IntegrationSmoke · `evidencias/4.3-smoke-2026-09-23.log` |
| SR2 | Tres clientes simultáneos: A reserva, B da de alta un modelo, C consulta y filtra. Las tres respuestas son correctas; el servidor sigue atendiendo. | Automático OK; manual pendiente | 2026-09-23 · IntegrationSmoke · `evidencias/4.3-smoke-2026-09-23.log` |
| Aislamiento | Cada cliente consulta sus propias reservas e historial; no aparecen datos de los demás. | Historial automático OK; reservas pendientes | 2026-09-23 · IntegrationSmoke · `evidencias/4.3-smoke-2026-09-23.log` |
| Error de solicitud | Enviar una solicitud con datos malformados pero trama completa: recibir código de error y luego completar otra solicitud en la misma conexión. | Automático OK; manual pendiente | 2026-09-23 · IntegrationSmoke · `evidencias/4.3-smoke-2026-09-23.log` |
| Desconexión | Desconectar un cliente mientras otros operan. El servidor y los demás clientes siguen funcionando. | Automático OK; manual pendiente | 2026-09-23 · IntegrationSmoke · `evidencias/4.3-smoke-2026-09-23.log` |
| Transferencia | Interrumpir una imagen durante la transferencia: no queda un archivo válido incompleto; los otros clientes siguen atendidos. | Pendiente | — |
| SR4 | Elegir `salir` en servidor: cerrar escucha y conexiones activas sin excepción sin manejar. | Pendiente | — |
| Configuración | Cambiar IP, puerto, carpeta de imágenes y demora sin recompilar; ejecutar en otra máquina. | Pendiente | — |
| Build Release | Compilar cliente y servidor en Release con la solución completa. | Local OK; Windows pendiente | 2026-09-23 · `dotnet build Edison.sln -c Release` · 0 errores, 0 advertencias |
| Protocolo | Documentar trama, códigos, longitudes y codificación real; verificar lecturas parciales. | Pendiente | — |
| Restricciones | Revisar uso de `Thread`, ausencia de `Task`, `BinaryFormatter` y parsers JSON para objetos. | Pendiente | — |
| Windows | Ejecutar cliente y servidor compilados en Release en Windows 10 u 11. | Pendiente | — |
| Entrega | PDF con enlace al repositorio en primera página, compilados, código y GitHub Release; subida a Gestión antes del plazo. | Pendiente | — |

## Registro de ejecución

Completar aquí cada corrida con fecha y commit. No marcar un caso por inferencia o por una prueba de otra versión.

| Fecha | Commit / entorno | Casos ejecutados | Resultado y evidencia | Responsable |
| --- | --- | --- | --- | --- |
| 2026-09-23 | `feature/4.3-pruebas-concurrencia-errores`, local macOS | Precarga, SR2, aislamiento de historial, error de solicitud, desconexión | Automático OK; [registro](evidencias/4.3-smoke-2026-09-23.log). Falta ejecución manual en tres consolas/equipos. | Codex |

## Riesgos conocidos por verificar

- Las PR #53 y #54 de cancelación y consulta de reservas aún deben integrarse en `develop` antes de cerrar CR6 y CR9 en esta matriz.
- El flujo actual de CR5 aparta stock al solicitar, por lo que no reproduce el rechazo por falta de unidades al procesar. Resolverlo con las features de solicitud y resolución de reservas antes de marcar CR5 como probado.
