# Prueba del catálogo en tiempo real por WebSocket

Procedimiento para comprobar CWP3 con Postman: el principal envía los cambios de precio y disponibilidad por WebSocket, incluidos los que se hacen desde el cliente TCP, y un cliente que se reconecta recupera los valores vigentes sin aplicar datos viejos. El contrato completo (mensajes, versiones y códigos de cierre) está en el README principal, sección "Servidor principal: catálogo en tiempo real por WebSocket".

Newman no ejecuta requests WebSocket, así que esta parte se prueba a mano.

## Por qué los requests no están en `Edison.postman_collection.json`

Postman no exporta requests WebSocket al formato de colección v2.1 que usa este repositorio. Además, una colección que mezcla HTTP y WebSocket pasa a ser multiprotocolo y pierde el soporte de scripts, del que dependen los tests de la colección `Edison`.

Por eso los requests WebSocket se crean a mano con los datos de esta guía y se guardan en una colección aparte, por ejemplo `Edison WebSocket`. **No agregarlos a la colección `Edison`.**

## Preparación

1. Levantar el sistema con datos de prueba (`EDISON_CARGAR_DATOS=true` en `server.env`) y la base vacía. Ver la sección Docker del README.
2. En Postman, con el entorno **Edison - local**, ejecutar **Catálogo y reservas / Login A**. Deja el token de `demo1` en `jwt`.
3. Abrir el cliente TCP en otra terminal (`docker compose run --rm client`) e iniciar sesión con `demo1` / `demo1234`.

Los modelos de prueba los creó cada usuario de prueba: BYD Dolphin es de `demo1`. Solo el creador puede modificar un modelo, y el servidor rechaza la modificación si el modelo no tiene unidades disponibles o si el stock nuevo no supera las unidades reservadas.

## Crear las dos conexiones

En la colección `Edison WebSocket`, crear dos requests de tipo **WebSocket**, **C1** y **C2**, con:

| Campo | Valor |
|---|---|
| URL | `ws://localhost:5001/ws/catalog` |
| Headers | `Authorization` = `Bearer {{jwt}}` |
| Message (Text) | `{"type":"subscribe"}` |

Si el principal no está en `localhost:5001`, usar el mismo host y puerto de `principal_url`, con el esquema `ws://` en lugar de `http://`.

## Registro de versiones

El cliente aplica un dato solo si su `version` es mayor que la última conocida para ese modelo; si no, lo descarta. Cada mensaje trae el estado completo del modelo, así que no hace falta haber recibido los anteriores.

Durante la prueba, anotar por cada conexión la última versión aplicada de BYD Dolphin:

| Paso | Mensaje en C2 | `version` | ¿Mayor que la última aplicada? | Acción | Última aplicada |
|---|---|---|---|---|---|
| 1 | snapshot | 3 | sí (no había) | aplicar | 3 |
| 2 | catalogChanged (precio) | 4 | sí | aplicar | 4 |
| 3 | catalogChanged (reserva) | 5 | sí | aplicar | 5 |
| 6 | snapshot al reconectar | 6 | sí | aplicar | 6 |

Los números son un ejemplo: dependen de cuántos cambios tuvo el modelo antes de la prueba.

Un dato viejo puede llegar después de uno nuevo. El servidor registra la conexión antes de leer el catálogo para no perder cambios, así que un `catalogChanged` con `version` 7 puede llegar antes que un `snapshot` leído con `version` 6. En ese caso el ítem del snapshot no es mayor que 7: se descarta y C2 conserva el valor de la versión 7.

## Pasos y resultado esperado

| # | Acción | Resultado esperado |
|---|---|---|
| 1 | **Connect** en C1 y en C2, y **Send** del mensaje `subscribe` en cada una | Cada conexión recibe un `snapshot` con todos los modelos. Anotar `price`, `availableUnits` y `version` de BYD Dolphin. |
| 2 | Cliente TCP: **2. Modificar un modelo**, BYD Dolphin, precio 30000 | Las dos conexiones reciben, sin enviar nada, `{"type":"catalogChanged","modelName":"BYD Dolphin","price":30000,...}` con `version` una más que la anotada. No se ejecutó ningún `GET /catalog`. |
| 3 | Cliente TCP: iniciar sesión con `demo2` y **6. Solicitar reserva** de BYD Dolphin | Las dos reciben `catalogChanged` con `availableUnits` una menos y `version` una más. La confirmación de la reserva unos segundos después no genera otro mensaje, porque no cambia la disponibilidad. |
| 4 | **Disconnect** en C2 | C2 queda cerrada. C1 sigue conectada. |
| 5 | Cliente TCP con `demo1`: **2. Modificar un modelo**, BYD Dolphin, otro stock (mayor que las unidades reservadas) | Solo C1 recibe `catalogChanged`, con el `availableUnits` nuevo y otra `version`. C2 no recibe nada: el servidor no guarda mensajes para conexiones cerradas. |
| 6 | **Connect** en C2 y **Send** `subscribe` | C2 recibe un `snapshot` con BYD Dolphin en el mismo `price`, `availableUnits` y `version` que el último mensaje de C1. Así recupera lo que cambió mientras estuvo desconectada. |
| 7 | Comparar con el registro de versiones de C2 | La versión del snapshot es mayor que la última aplicada antes del paso 4: se aplica. Ninguna versión anotada en C2 retrocede. |
| 8 | Ejecutar **Catálogo y reservas / Catálogo** en la colección `Edison` | `GET /catalog` devuelve los mismos valores y la misma `version` de BYD Dolphin que el último mensaje WebSocket. |

## Casos de error

| Acción | Resultado esperado |
|---|---|
| Conectar sin el header `Authorization`, o con un token alterado | El handshake responde `401` y no se abre la conexión. |
| Enviar un request HTTP `GET` común a `{{principal_url}}/ws/catalog`, con el token | `400` con `{"code":"websocket_required",...}`. Sin token responde `401` antes de llegar a esa validación. |
| Enviar `{"type":"hola"}` por una conexión abierta | `{"type":"error","code":"invalid_message",...}`. La conexión sigue abierta. |
| Cerrar una conexión con **Disconnect** | Las demás conexiones siguen recibiendo cambios. |

El token se valida solo en el handshake: una conexión abierta sigue activa aunque el token venza después.
