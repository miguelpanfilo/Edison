# Prueba de integración de reservas

Requiere .NET 8 y una base MySQL descartable inicializada con `schema.sql`.
Ejecutar desde la raíz del repositorio:

```sh
docker run --detach --rm --name edison-reservation-test \
  --publish 127.0.0.1:13316:3306 \
  --env MYSQL_ALLOW_EMPTY_PASSWORD=yes --env MYSQL_DATABASE=edison_test mysql:8.4
# Esperar a que MySQL acepte conexiones antes de cargar el esquema.
docker exec -i edison-reservation-test mysql -uroot edison_test < schema.sql
EDISON_TEST_DB='Server=127.0.0.1;Port=13316;Database=edison_test;User ID=root;SSL Mode=None' \
  dotnet run --project tests/ReservationReconciliation/ReservationReconciliation.csproj
docker stop edison-reservation-test
```

La prueba usa un modelo único y elimina sus registros y comprobantes al terminar.
Verifica persistencia, permisos de cancelación, devolución de cupo una sola vez,
confirmación y comprobantes, conservación del comprobante al cancelar una reserva
confirmada, 50 carreras concurrentes de confirmación/cancelación y cierre con un
temporizador pendiente de 60 segundos. Usa repositorios y servicios reales; no
recorre la interfaz de consola ni el protocolo TCP.
