# Colección Postman de Edison

Con esta colección se prueban desde Postman los endpoints REST del servidor principal y del servidor de pagos. El cliente web de pagos es la consola `Edison.PaymentsClient` (ver [Cliente de pagos](../README.md#cliente-de-pagos)).

La colección y el entorno están en el formato de colección v3 de Postman: un archivo YAML por request, con los requests HTTP y WebSocket en la misma colección. Requiere Postman 12 o posterior. Newman no ejecuta este formato; desde la terminal se usa el [Postman CLI](#ejecución-desde-la-terminal).

| Ruta | Contenido |
|---|---|
| `collections/Edison/` | Colección `Edison`, con una carpeta por grupo de escenarios |
| `environments/Edison - local.environment.yaml` | Entorno de ejemplo `Edison - local`, sin token |
| `websocket.md` | Prueba manual del catálogo en tiempo real por WebSocket |

## Abrir la colección y elegir el entorno

1. En la app de Postman, conectar un workspace a la carpeta del repositorio con Native Git y abrir la vista local (Local View). Los pasos están en [Set up Native Git](https://learning.postman.com/docs/use/native-git/setup). En esa vista, los cambios se guardan en los archivos de `postman/`.
2. Elegir el entorno **Edison - local** en el selector de entornos.
3. Ajustar las variables si el despliegue no usa los valores por defecto:

| Variable | Valor de ejemplo | Uso |
|---|---|---|
| `principal_url` | `http://localhost:5001` | REST del servidor principal |
| `pagos_url` | `http://localhost:5004` | REST del servidor de pagos |
| `usuario` | `demo1` | Usuario de prueba |
| `password` | `demo1234` | Contraseña de ejemplo |
| `jwt` | vacío | Token de la sesión; lo completa el request **Login** |
| `jwt_usuario`, `jwt_vencimiento` | vacío | Identidad y vencimiento leídos del token |
| `usuario_b`, `password_b` | `demo2`, `demo1234` | Segundo usuario, B, para comparar reservas |
| `jwt_b` | vacío | Token de B; lo completa el request **Login B** |
| `usuario_sin_reservas`, `password_sin_reservas` | `demo3`, `demo1234` | Usuario que no tiene reservas |
| `catalogo_versiones` | vacío | Última versión, precio y unidades vistos de cada modelo |
| `reservas_a_ids` | vacío | IDs de las reservas de A, para compararlos con las de B |
| `reserva_a_id`, `reserva_a_modelo`, `reserva_a_precio` | vacío | Reserva confirmada más reciente de A (R1) |
| `reserva_a_version` | vacío | Versión del modelo de R1 vista en **Catálogo** |
| `clave_interna` | `edison-clave-interna-dev` | Clave interna de desarrollo, la misma de `payments.env.variables`; la envían los requests a `/webhook/acreditacion` |
| `pago_*`, `rechazo_*`, `reintento_*`, `ajena_*`, `vendida_*`, `pausa_*` | vacío | Reserva, clave de idempotencia e intento de cada escenario de pagos |

Los usuarios `demo1`, `demo2` y `demo3` existen si el servidor principal se inició con `EDISON_CARGAR_DATOS=true` sobre una base vacía. Ese mismo seed deja las reservas que necesitan las carpetas: tres de `demo1` (Tesla Model 3, Renault Kwid E-Tech y BYD Dolphin) y una de `demo2` (Tesla Model 3), que se confirman solas a los 10 segundos. `demo3` no tiene reservas. Cualquier usuario registrado desde el cliente TCP sirve igual, si se le hacen las reservas a mano.

Las variables de la última tabla las completan los scripts: no hace falta buscar IDs en MySQL.

`jwt` y `jwt_b` no están marcadas como secretas: el Postman CLI no deja que los scripts escriban en variables secretas, y con esa marca los requests salen sin token.

## Autenticación

La autenticación es stateless: el servidor principal emite un JWT firmado y no guarda sesión. Cada request protegido lleva el token en `Authorization: Bearer`, y el servidor de pagos lo valida con la misma clave, emisor y destinatario.

- **Login** guarda el token en `jwt` solo si la respuesta es 200, después de comprobar que el JWT identifica al usuario (`sub`) y tiene vencimiento futuro (`exp`).
- La colección envía `Bearer {{jwt}}` en todos los requests que no definen otra autenticación. No hace falta copiar el token.
- Los requests de B usan `Bearer {{jwt_b}}`, así A y B pueden estar autenticados a la vez sin pisarse el token.
- **Logout local** vacía `jwt`, `jwt_usuario`, `jwt_vencimiento` y `jwt_b` del entorno activo y comprueba que el siguiente request sale sin `Authorization` y recibe 401. No revoca el JWT: el servidor no tiene endpoint de revocación, así que un token copiado antes del logout sigue siendo válido hasta su vencimiento.

## Carpeta Autenticación

Se ejecuta en orden, con la configuración normal del servidor: clic derecho sobre la carpeta, **Run folder**.

| Request | Resultado esperado |
|---|---|
| Login con credencial inválida | 401; el token guardado no cambia |
| Request protegido sin token | 401 |
| Login | 200; guarda el JWT |
| Principal: usuario autenticado | 200 con el usuario del token |
| Principal: token alterado | 401; cambia un carácter de la firma sin tocar `jwt` |
| Pagos: request sin token | 401 |
| Pagos: acepta el JWT del principal | 422; pagos supera la autenticación y rechaza una reserva vacía, sin registrar ninguna solicitud |
| Logout local | 401; el entorno queda sin token |
| Pagos: request después del logout | 401 |

## Carpeta Catálogo y reservas

Consulta `GET /catalog` y `GET /reservations/me` con dos usuarios. Las reservas no se crean por REST: las deja el seed, o se hacen antes desde el cliente TCP.

**Preparación.** Con el seed no hace falta nada. Sin el seed, desde el cliente TCP: `demo1` reserva BYD Dolphin (R1, a 28000), `demo2` reserva cualquier modelo, `demo3` no reserva, y se espera la confirmación (`EDISON_TIEMPO_CONFIRMACION_SEGUNDOS`, 10 por defecto).

| Request | Resultado esperado |
|---|---|
| Login A | 200; guarda el JWT de A en `jwt` |
| Login B | 200; guarda el JWT de B en `jwt_b` |
| Catálogo sin token | 401 |
| Catálogo | 200; cada modelo con nombre, precio, unidades disponibles y versión; ninguna versión anterior a la ya vista |
| Reservas de A | 200; estado, precio reservado y condición de pago coherentes; guarda R1 |
| Reservas de B | 200; A y B no comparten ninguna reserva |
| Reservas de un usuario sin reservas | 200 con `[]` |

**Reservas ajenas.** No hay un endpoint que reciba el usuario o el ID de una reserva: `GET /reservations/me` toma el usuario del token. Por eso la prueba no espera un 403. Comprueba que, consultando cada uno con su propio token, A y B no reciben ninguna reserva en común.

**Versiones.** `Catálogo` guarda en `catalogo_versiones` la última versión de cada modelo y aplica la misma regla que el cliente WebSocket: un dato se aplica solo si su `version` es mayor que la conocida. Si el servidor devolviera una versión anterior, el test falla. Para empezar de cero, vaciar `catalogo_versiones`.

## Carpeta Precio vigente y precio reservado

Comprueba que cambiar el precio de un modelo no cambia el precio de las reservas ya hechas.

1. Ejecutar **Catálogo y reservas**. **Reservas de A** guarda R1 y la versión del modelo, y los imprime en la consola. R1 es la reserva confirmada más reciente de A; con el seed es BYD Dolphin, pero las reservas creadas en el mismo segundo no tienen un orden garantizado, así que conviene mirar el modelo que imprime.
2. Desde el cliente TCP, con el creador del modelo de R1 (`demo1` para BYD Dolphin), modificar su precio, por ejemplo a 30000.
3. Ejecutar **Precio vigente y precio reservado** en el mismo entorno. Con el Postman CLI, que no conserva el entorno entre ejecuciones, pasar los valores impresos en el paso 1 (ver [Ejecución desde la terminal](#ejecución-desde-la-terminal)).

| Request | Resultado esperado |
|---|---|
| Login A | 200; guarda el JWT de A |
| Catálogo después del cambio de precio | BYD Dolphin con precio 30000, distinto del reservado, y una versión posterior a la vista en el paso 1 |
| La reserva conserva el precio reservado | R1 sigue con `reservedPrice` 28000 |

Si se ejecuta sin cambiar el precio, los tests de versión y de precio fallan.

## Carpeta Catálogo vacío

Requiere un servidor principal con la base vacía, por lo que no forma parte de la ejecución normal. Se usa un proyecto de Compose aparte, con volúmenes propios, para no tocar la base de las otras pruebas:

```bash
docker compose down                        # conserva los volúmenes
docker compose -p edison-vacio up -d server
docker compose -p edison-vacio run --rm client
```

1. En el cliente TCP, **1. Registrarse** con el usuario y la contraseña de `usuario` y `password`, sin dar de alta modelos.
2. Ejecutar la carpeta **Catálogo vacío**: `GET /catalog` responde 200 con `[]`.
3. Borrar el proyecto con sus volúmenes y volver al sistema de siempre:

```bash
docker compose -p edison-vacio down -v
docker compose up -d
```

`server.env.variables` deja `EDISON_CARGAR_DATOS=false`, así que el proyecto nuevo arranca sin datos de prueba. Si `server.env` lo cambia a `true`, quitar esa línea antes del paso 1.

## WebSocket

La carpeta **WebSocket** tiene dos conexiones, C1 y C2, al catálogo en tiempo real. Se prueban a mano desde la app: el Postman CLI no ejecuta requests WebSocket y los omite al correr la colección (`Skipping 2 unsupported item(s)`). Pasos, mensajes y resultados esperados en [`websocket.md`](websocket.md).

## Carpeta Token vencido

Requiere iniciar el servidor principal con una duración de token de 0 minutos, por lo que no forma parte de la ejecución normal. Con esa configuración todo token nace vencido.

1. Agregar a `server.env`:
   ```
   EDISON_JWT_DURACION_MINUTOS=0
   ```
2. Recrear el servidor principal:
   ```bash
   docker compose up -d --force-recreate --no-deps server
   ```
3. Ejecutar la carpeta **Token vencido**: el login responde 200 y los requests protegidos del principal y de pagos responden 401.
4. Quitar la línea de `server.env` y recrear el servidor otra vez.

## Pagos

Las carpetas de pagos usan la API REST del servidor de pagos (`pagos_url`) con el JWT del principal. Cada una hace su propio login y busca sus reservas con `GET /reservations/me`, así que se puede ejecutar sola. Cada carpeta consume una reserva confirmada de `demo1`: las reservas del seed alcanzan para una ejecución completa. Para repetir, volver a cargar el seed (ver [Ejecución completa desde cero](#ejecución-completa-desde-cero)) o hacer nuevas reservas desde el cliente TCP.

**Clave de idempotencia.** `POST /payments` recibe `reservationId` y `requestKey`. Cada operación nueva genera su clave con `{{$guid}}` en el script previo y la guarda en el entorno. Los requests que simulan un reintento reutilizan la clave guardada. Repetir una clave con la misma reserva devuelve el intento ya creado (200), y repetirla con otra reserva da 409.

**Procesamiento en segundo plano.** La entrega del webhook al principal (cada 10 s) y la liberación de una reserva tras un rechazo (cada 15 s) no son inmediatas. Los requests que las comprueban consultan el intento cada 2 s, hasta 45 s, antes de enviarse, y dejan en la consola cuánto esperaron (por ejemplo, `state=Sold tras 5 consultas en 8 s`). El Postman CLI muestra esas consultas como `[errored] Could not read response data`: es solo la presentación de los requests que lanza un script, no un error.

### Carpeta Pago acreditado e idempotencia

| Request | Resultado esperado |
|---|---|
| Login A | 200; guarda el JWT de A |
| Reserva de A para pagar | 200; elige la reserva confirmada más reciente con "Pago pendiente" |
| Solicitar pago con un importe agregado | 201; intento `Pending`, sin procesar y sin importe. El cuerpo incluye `"amount": 1`, que no es parte del contrato |
| Repetir la solicitud con la misma clave | 200 con el mismo intento: no crea otro |
| Misma clave con otra reserva | 409 `conflict` |
| Procesar como acreditado | `Accredited` por el precio reservado (no por el `amount` enviado), con la notificación al principal `Pending` |
| Procesar de nuevo con otro resultado | El resultado ya registrado no cambia |
| Pago entregado al principal | Espera la entrega: `Sold` y notificación `Delivered` |
| Reserva vendida en el principal | `Sold`, "Pago completado" y el mismo precio reservado |
| Historial de la reserva pagada | Un solo intento, vendido por el precio reservado |
| Notificación sin clave interna | 401 |
| Notificación con importe adulterado | 422 `amount_mismatch` |
| Notificación repetida | 200 con el `saleId` de la venta |
| Notificación repetida otra vez | 200 con el mismo `saleId`: no registra otra venta |

Las notificaciones llaman a `POST /webhook/acreditacion` del principal, el endpoint interno que usa el servidor de pagos, con la clave de `clave_interna`. Comprueban el contrato del webhook: una misma notificación no genera dos ventas y un importe distinto del autorizado se rechaza.

### Carpeta Pago rechazado y reintento

| Request | Resultado esperado |
|---|---|
| Login A | 200 |
| Reserva de A para pagar | Otra reserva confirmada de A con pago pendiente |
| Solicitar pago | 201 con una clave nueva |
| Procesar como rechazado | `Rejected` con el precio reservado, sin notificación y con la liberación `Pending` |
| Reserva liberada | Espera la liberación: `release` `Completed` |
| Reserva sigue elegible | La reserva sigue `Confirmed` con "Pago pendiente" |
| Repetir la clave rechazada | 200 con el intento rechazado: una clave usada no sirve para pagar de nuevo |
| Reintentar con una clave nueva | 201; un intento distinto |
| Procesar el reintento como acreditado | `Accredited` por el precio reservado |
| Reintento entregado al principal | Espera la entrega: `Sold` y `Delivered` |
| Historial con el rechazo y el reintento | Los dos intentos, el rechazado y el vendido, ambos con el precio reservado |

### Carpeta Pagos inválidos

Necesita una reserva confirmada de B (la del seed) y una reserva vendida de A, que deja **Pago acreditado e idempotencia**.

| Request | Resultado esperado |
|---|---|
| Login A, Login B | 200 |
| Reserva de B | Una reserva confirmada de B con pago pendiente |
| Reserva vendida de A | Una reserva `Sold` de A |
| A pide el pago de la reserva de B | 404 `not_found`: pagos le pregunta al principal antes de registrar la solicitud, y una reserva ajena se responde igual que una inexistente |
| A no tiene intentos sobre la reserva de B | El historial de A sobre esa reserva no tiene la clave enviada: no se registró nada |
| La reserva de B sigue elegible | `Confirmed` con "Pago pendiente" |
| Pedir el pago de una reserva vendida | 409 `not_eligible`, "La reserva ya fue vendida." |
| La reserva vendida conserva solo su pago | El historial no tiene la clave enviada y conserva el intento `Sold` |
| Procesar con un resultado inválido | 422 `invalid_data`, sobre el intento vendido: el resultado se valida antes de mirar el intento |

Una reserva pendiente no se puede preparar de forma reproducible, porque el principal la confirma sola a los 10 s. La reserva bloqueada por otro pago en curso se prueba en **Webhook pausado**.

### Carpetas Webhook pausado y Webhook reactivado

Comprueban que un pago acreditado no es una venta hasta que el principal recibe la notificación, y que la notificación se envía al reactivarla. La notificación se desactiva con `EDISON_WEBHOOK_HABILITADO=false` en el servidor de pagos, que solo lee esa variable al iniciar. Por eso son dos carpetas, con un reinicio de pagos en el medio:

1. Crear `payments.env` con `EDISON_WEBHOOK_HABILITADO=false` y recrear pagos.
2. Ejecutar **Webhook pausado**. Imprime `pausa_reserva_id` y `pausa_intento_id`.
3. Borrar `payments.env` y recrear pagos.
4. Ejecutar **Webhook reactivado** con esos dos valores.

Los comandos están en [Ejecución completa desde cero](#ejecución-completa-desde-cero).

**Webhook pausado**

| Request | Resultado esperado |
|---|---|
| Login A, Reserva de A para pagar, Solicitar pago | Como en las otras carpetas |
| Procesar como acreditado | `Accredited` por el precio reservado, notificación `Pending` |
| La notificación sigue pendiente | Después de 15 s, más que el ciclo de envío, sigue `Accredited` y `Pending` |
| La reserva sigue sin vender | `Confirmed` con "Pago pendiente" en el principal |
| Otro pago con una clave nueva | 409 `not_eligible`: la reserva está bloqueada por el pago acreditado y no se registra otro intento |

**Webhook reactivado**

| Request | Resultado esperado |
|---|---|
| Login A | 200 |
| Pago entregado al principal | Espera la entrega: `Sold` y `Delivered` |
| Reserva vendida en el principal | `Sold`, "Pago completado" |
| Historial de la reserva | Solo el intento vendido |

Si se ejecuta **Webhook reactivado** con la notificación todavía desactivada, la espera vence a los 45 s y los tests de venta fallan.

## Ejecución desde la terminal

El [Postman CLI](https://learning.postman.com/docs/postman-cli/postman-cli-installation) ejecuta la colección sin abrir la app. Desde la raíz del repositorio:

```bash
postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Autenticación"
```

`-i` elige una carpeta y se puede repetir. Para usar otros usuarios sin editar el entorno, agregar `--env-var usuario=... --env-var password=...` (y lo mismo con `usuario_b` y `usuario_sin_reservas`).

Una colección local que no está vinculada a un workspace se ejecuta igual, pero sus resultados no se suben a Postman.

El CLI no guarda las variables entre ejecuciones. Para la carpeta **Precio vigente y precio reservado**, la primera ejecución imprime los valores de R1 en la consola y la segunda los recibe con `--env-var`:

```bash
postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Catálogo y reservas"
# Reservas de A imprime reserva_a_id, reserva_a_modelo, reserva_a_precio y reserva_a_version

# cambiar el precio desde el cliente TCP

postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Precio vigente y precio reservado" \
  --env-var reserva_a_id=<id> --env-var "reserva_a_modelo=BYD Dolphin" \
  --env-var reserva_a_precio=28000 --env-var reserva_a_version=<versión>
```

## Ejecución completa desde cero

Desde la raíz del repositorio, con `EDISON_CARGAR_DATOS=true` en `server.env`. El primer comando borra la base y las estadísticas locales: el seed solo se carga sobre una base vacía.

```bash
docker compose down -v
docker compose up -d
# esperar unos 10 s a que se confirmen las reservas del seed

# 1. Autenticación, catálogo, reservas y pagos (imprime los valores de R1)
postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Autenticación" -i "Catálogo y reservas" \
  -i "Pago acreditado e idempotencia" -i "Pago rechazado y reintento" -i "Pagos inválidos"

# 2. Precio vigente y precio reservado: cambiar el precio del modelo de R1 desde el cliente TCP
#    y ejecutar la carpeta con los valores impresos (ver la sección anterior)

# 3. Webhook pausado
echo 'EDISON_WEBHOOK_HABILITADO=false' > payments.env
docker compose up -d --force-recreate --no-deps payments
postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Webhook pausado"
# imprime pausa_reserva_id y pausa_intento_id

# 4. Webhook reactivado
rm payments.env
docker compose up -d --force-recreate --no-deps payments
postman collection run postman/collections/Edison \
  -e "postman/environments/Edison - local.environment.yaml" \
  -i "Webhook reactivado" \
  --env-var pausa_reserva_id=<id> --env-var pausa_intento_id=<id>
```

**Catálogo vacío** y **Token vencido** necesitan otra configuración del servidor y se ejecutan aparte, con sus pasos. La prueba **WebSocket** se hace desde la app.

## Sin credenciales en el repositorio

Los scripts guardan los tokens en el entorno. Antes de commitear cambios hechos desde la app, ejecutar **Logout local** y confirmar que ningún archivo de `postman/` contiene un JWT:

```bash
grep -rl eyJ postman/collections postman/environments
```
