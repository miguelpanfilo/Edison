# Colección Postman de Edison

Con esta colección se prueban desde Postman los endpoints REST del servidor principal y del servidor de pagos. El cliente web de pagos es la consola `Edison.PaymentsClient` (ver [Cliente de pagos](../README.md#cliente-de-pagos)).

| Archivo | Contenido |
|---|---|
| `Edison.postman_collection.json` | Colección `Edison`, con una carpeta por grupo de escenarios |
| `Edison.local.postman_environment.json` | Entorno de ejemplo `Edison - local`, sin token |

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

El usuario `demo1` existe si el servidor principal se inició con `EDISON_CARGAR_DATOS=true`. Cualquier usuario registrado desde el cliente TCP sirve igual.

## Autenticación

La autenticación es stateless: el servidor principal emite un JWT firmado y no guarda sesión. Cada request protegido lleva el token en `Authorization: Bearer`, y el servidor de pagos lo valida con la misma clave, emisor y destinatario.

- **Login** guarda el token en `jwt` solo si la respuesta es 200, después de comprobar que el JWT identifica al usuario (`sub`) y tiene vencimiento futuro (`exp`).
- La colección envía `Bearer {{jwt}}` en todos los requests que no definen otra autenticación. No hace falta copiar el token.
- **Logout local** vacía `jwt`, `jwt_usuario` y `jwt_vencimiento` del entorno activo y comprueba que el siguiente request sale sin `Authorization` y recibe 401. No revoca el JWT: el servidor no tiene endpoint de revocación, así que un token copiado antes del logout sigue siendo válido hasta su vencimiento.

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

## Exportar sin credenciales

Los scripts guardan el token como valor actual del entorno, y Postman solo exporta los valores iniciales. Antes de versionar una exportación, ejecutar **Logout local** y confirmar que el archivo no contiene un JWT:

```bash
grep -c eyJ postman/*.json
```
