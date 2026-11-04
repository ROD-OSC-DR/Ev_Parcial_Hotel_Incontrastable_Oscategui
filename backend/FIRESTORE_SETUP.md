# Configuración de Cloud Firestore

La API .NET es el único componente que se conecta a Firestore. El navegador y Vercel solo consumen la API; `conexionfirebase.html` es un ejemplo independiente para la colección `empleados` y no forma parte del flujo de habitaciones o reservas.

## Preparación del proyecto

1. En Google Cloud/Firebase, habilita la API de Cloud Firestore y crea la base `(default)` en la ubicación acordada `nam5`. La ubicación no se puede cambiar después.
2. Crea una cuenta de servicio para la API y asígnale el rol mínimo requerido para operaciones de lectura y escritura de Firestore (por ejemplo, `Cloud Datastore User`).
3. La aplicación inicializa `habitaciones` con ocho opciones de muestra solo cuando esa colección está vacía. No lee ni modifica `empleados`. La secuencia de identificadores se guarda en `_sistema/secuencias`.
4. `reservas` guarda las solicitudes y el detalle de precios vigente en el momento de crearlas para conservar el total histórico.

## Ejecución local

Define `FIRESTORE_PROJECT_ID` con el ID del proyecto de **pruebas**, no el de producción, y opcionalmente `FIRESTORE_DATABASE_ID=(default)`. Proporciona las credenciales mediante Application Default Credentials, por ejemplo, configurando `GOOGLE_APPLICATION_CREDENTIALS` con la ruta a un archivo de cuenta de servicio guardado fuera del repositorio. Nunca agregues ese archivo a Git ni lo compartas en el frontend. La API no arranca si falta el ID explícito del proyecto, para evitar que una ejecución local apunte accidentalmente a producción.

Para usar Firestore Emulator, configura `FIRESTORE_EMULATOR_HOST` y asigna `FIRESTORE_PROJECT_ID` a un proyecto de prueba.

## Despliegue en Render

`render.yaml` configura los identificadores no secretos del proyecto y la base. En Render, agrega la clave privada de la cuenta de servicio como un **Secret File** y define `GOOGLE_APPLICATION_CREDENTIALS` con la ruta exacta que Render asigne a ese archivo. No pegues la clave en `render.yaml`, en variables de texto compartibles, ni en el repositorio. El despliegue necesita esas credenciales antes de iniciar: la API inicializa el catálogo y comprueba Firestore en el endpoint `/api/salud`.

Configura también `FRONTEND_ORIGINS` en Render con el origen exacto del sitio desplegado en Vercel (por ejemplo, `https://tu-dominio.vercel.app`, sin una ruta). En Vercel, verifica que `API_BASE_URL` apunte al dominio HTTPS de la API de Render.

Si las colecciones ya contienen datos, el sembrado no reemplaza habitaciones; revisa antes de usar la API por primera vez que el proyecto y base configurados sean los previstos.

## Acceso público actual

- Los `GET` del catálogo de habitaciones siguen disponibles.
- `POST /api/reservas` registra solicitudes públicas; no confirma disponibilidad ni procesa pagos.
- Los `POST`, `PUT` y `DELETE` de habitaciones, y la lectura/edición/eliminación de reservas, responden `403` hasta implementar autenticación administrativa.
- Las solicitudes públicas todavía no tienen CAPTCHA ni límite de frecuencia. Añade esas protecciones antes de aceptar tráfico real de forma amplia.

El servidor usa credenciales de Google (ADC/IAM); no se debe habilitar acceso directo desde el SDK web para estas colecciones. Conserva cualquier regla existente para `empleados` y revisa las reglas de Firestore para que los clientes no puedan leer o modificar las colecciones privadas.
