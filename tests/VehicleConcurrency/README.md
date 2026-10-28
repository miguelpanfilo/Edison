# Prueba de concurrencia de vehículos

Requiere .NET 8 y una base MySQL descartable inicializada con `schema.sql`.
Usar la preparación de contenedor indicada en `tests/ReservationReconciliation/README.md` y ejecutar desde la raíz:

```sh
EDISON_TEST_DB='Server=127.0.0.1;Port=13316;Database=edison_test;User ID=root;SSL Mode=None' \
  dotnet run --project tests/VehicleConcurrency/VehicleConcurrency.csproj
```

La prueba usa repositorio y servicio reales. Pausa los callbacks entre la lectura y
la escritura para cruzar una edición con una reserva, una asociación de imagen con
una liberación y una baja con una reserva. Comprueba el estado final, el rechazo de
una segunda reserva sin stock, los duplicados y la liberación del semáforo tras
excepciones. Crea modelos únicos y los elimina al terminar. No recorre TCP.

La exclusión mutua alcanza a las escrituras que pasan por la misma instancia de
`VehicleRepository`, como ocurre en `TcpServer`. No coordina otros procesos ni
revierte operaciones que requieren varias escrituras en repositorios distintos.
