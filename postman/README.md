# Colección Postman de Edison

El cliente web de pagos no tiene interfaz propia: los endpoints REST del servidor principal y del servidor de pagos se consumen desde Postman con esta colección.

| Archivo | Contenido |
|---|---|
| `Edison.postman_collection.json` | Colección `Edison`, con una carpeta por grupo de escenarios |
| `Edison.local.postman_environment.json` | Entorno de ejemplo `Edison - local`, sin token |
| `websocket.md` | Prueba manual del catálogo en tiempo real por WebSocket |

## Importar y elegir el entorno

1. En Postman, **Import** y seleccionar los dos archivos.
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

Los usuarios `demo1`, `demo2` y `demo3` existen si el servidor principal se inició con `EDISON_CARGAR_DATOS=true`. Cualquier usuario registrado desde el cliente TCP sirve igual.

Las variables de la última tabla las completan los scripts: no hace falta buscar IDs en MySQL.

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

1. Ejecutar **Catálogo y reservas**.
2. Desde el cliente TCP, con `demo1`, modificar el precio de BYD Dolphin a 30000.
3. Ejecutar **Precio vigente y precio reservado** en el mismo entorno.

| Request | Resultado esperado |
|---|---|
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

La prueba del catálogo en tiempo real se hace a mano, porque Newman no ejecuta requests WebSocket. Pasos, mensajes y resultados esperados en [`websocket.md`](websocket.md).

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

Con Node.js instalado, [Newman](https://github.com/postmanlabs/newman) ejecuta la misma colección sin abrir Postman:

```bash
npx newman run postman/Edison.postman_collection.json \
  -e postman/Edison.local.postman_environment.json \
  --folder "Autenticación"
```

Newman no guarda las variables entre ejecuciones. Para la carpeta **Precio vigente y precio reservado**, exportar el entorno de la primera ejecución y usarlo en la segunda:

```bash
npx newman run postman/Edison.postman_collection.json \
  -e postman/Edison.local.postman_environment.json \
  --folder "Catálogo y reservas" --export-environment /tmp/edison-env.json

# cambiar el precio desde el cliente TCP

npx newman run postman/Edison.postman_collection.json \
  -e /tmp/edison-env.json --folder "Precio vigente y precio reservado"
```

El entorno exportado contiene los JWT de A y B: no versionarlo.

## Exportar sin credenciales

Los scripts guardan el token como valor actual del entorno, y Postman solo exporta los valores iniciales. Antes de versionar una exportación, ejecutar **Logout local** y confirmar que el archivo no contiene un JWT:

```bash
grep -c eyJ postman/*.json
```
