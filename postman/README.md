# Colección Postman de Edison

El cliente web de pagos no tiene interfaz propia: los endpoints REST del servidor principal y del servidor de pagos se consumen desde Postman con esta colección.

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

Los usuarios `demo1`, `demo2` y `demo3` existen si el servidor principal se inició con `EDISON_CARGAR_DATOS=true`. Cualquier usuario registrado desde el cliente TCP sirve igual.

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

Consulta `GET /catalog` y `GET /reservations/me` con dos usuarios. El cliente web no crea reservas: los datos se preparan antes con el cliente TCP.

**Preparación.** Desde el cliente TCP, con datos de prueba recién cargados:

1. `demo1` solicita una reserva de BYD Dolphin (R1, a 28000).
2. `demo2` solicita una reserva de cualquier modelo.
3. Esperar la confirmación (`EDISON_TIEMPO_CONFIRMACION_SEGUNDOS`, 10 por defecto).

`demo3` no reserva nada.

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

1. Ejecutar **Catálogo y reservas**. **Reservas de A** guarda R1 y la versión del modelo, y los imprime en la consola.
2. Desde el cliente TCP, con `demo1`, modificar el precio de BYD Dolphin a 30000.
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

## Sin credenciales en el repositorio

Los scripts guardan los tokens en el entorno. Antes de commitear cambios hechos desde la app, ejecutar **Logout local** y confirmar que ningún archivo de `postman/` contiene un JWT:

```bash
grep -rl eyJ postman/collections postman/environments
```
