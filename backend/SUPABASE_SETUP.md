# Integración con Supabase PostgreSQL

La API .NET usa Npgsql para conectarse directamente a PostgreSQL desde el servidor. El navegador no se conecta a Supabase ni recibe credenciales de base de datos. El contrato HTTP del frontend permanece en la API.

## Preparar Supabase

1. Crea un proyecto en [Supabase](https://supabase.com/dashboard) y espera a que la base de datos esté disponible.
2. Abre **SQL Editor**, crea una consulta nueva, pega el contenido actualizado de `supabase/schema.sql` y ejecútala. Es idempotente: conserva las tablas, agrega `auth_user_id` a reservas existentes y crea un registro privado de roles; las reservas antiguas quedan sin propietario.
3. En **Project Settings → Database → Connection string**, selecciona una conexión para servidor y toma sus valores de host, puerto, base de datos, usuario y contraseña. La API espera formato ADO.NET:
   `Host=...;Port=...;Database=postgres;Username=...;Password=...;SSL Mode=Require`
   Si el panel solo muestra una URI, usa sus mismos valores para formar esa cadena; no pegues la URI directamente. Si el host directo no es accesible desde Render, selecciona el pooler de Supabase y usa los valores/puerto que muestra el panel para ese pooler.
4. No uses la `anon` key ni la `service_role` key como sustituto de la cadena PostgreSQL. La cadena contiene la contraseña de la base; mantenla privada y úsala solo en la API.
5. En **Authentication → URL Configuration**, configura el origen local del frontend como Site URL (`http://localhost:5173`) y añade `http://localhost:5173/**` a Redirect URLs. Añade el dominio real de Vercel antes de desplegar.
6. Copia el **Project URL** y la **publishable key** (o la antigua `anon` key) para el frontend. La publishable key se usa en el navegador y no es una contraseña; nunca uses la `service_role` key allí.

## Probar localmente

Usa una base de pruebas y configura la cadena y URL antes de iniciar la API:

```powershell
$env:SUPABASE_DB_CONNECTION_STRING="Host=...;Port=5432;Database=postgres;Username=postgres;Password=...;SSL Mode=Require"
$env:SUPABASE_URL="https://tu-proyecto.supabase.co"
dotnet run --project backend\HotelIncontrastable.Api --urls http://localhost:5050
```

La API requiere que ejecutes `supabase/schema.sql` primero y verifica la conexión al arrancar. Si `habitaciones` está vacía, inserta ocho habitaciones de demostración; no reemplaza datos existentes. `categorias`, `servicios` y `promociones` siguen siendo datos estáticos del catálogo en la aplicación.

En `frontend/config.js`, define localmente `supabaseUrl` con el Project URL y `supabasePublishableKey` con la clave publicable. Son valores aptos para el cliente; nunca pongas la contraseña PostgreSQL ni la `service_role` key en ese archivo.

Comprueba `/api/salud`, `/api/productos`, registro/login y una reserva autenticada. El token de acceso se valida en la API contra el emisor y audiencia de Supabase; la reserva guarda el UUID autenticado, no acepta del navegador el correo como identidad. No pruebes con la base de producción.

## Preparar el despliegue de producción

Los dominios actuales son `https://ev-parcial-hotel-incontrastable-oscategui.onrender.com` para la API y `https://evparcialhotelincontrastableoscateg-six.vercel.app` para el frontend. La API y el CORS quedan configurados para ese origen de Vercel en `render.yaml`. No publiques credenciales PostgreSQL en Vercel ni en el repositorio.

Como el proyecto actual ya contiene datos de demostración y pruebas de login/reservas, para operar con clientes reales crea un proyecto Supabase separado para producción. Ejecuta allí `supabase/schema.sql`, carga solo el catálogo real, registra una cuenta administradora y asígnale el rol `admin`. Mantén este proyecto actual como desarrollo/demo; no copies sus usuarios ni reservas de prueba a producción.

### API en Render

1. Crea un Web Service desde el repositorio y usa el Blueprint de `render.yaml` o configura Docker con `Dockerfile` en la raíz.
2. Configura estas variables en Render:
   - `SUPABASE_DB_CONNECTION_STRING`: cadena PostgreSQL de servidor, guardada como secreto.
   - `SUPABASE_URL`: Project URL HTTPS de Supabase.
   - `FRONTEND_ORIGINS`: `render.yaml` ya establece el origen HTTPS exacto actual de Vercel. Si cambias el dominio o añades uno propio, actualiza este valor con los orígenes exactos separados por coma, por ejemplo `https://evparcialhotelincontrastableoscateg-six.vercel.app,https://reservas.ejemplo.com`.
3. No uses `*`, rutas, `/**` ni URLs de previsualización indiscriminadas. Para previsualizaciones, agrega solo los orígenes concretos que realmente necesites.
4. La API valida `FRONTEND_ORIGINS` al iniciar y no arranca en Production si falta o contiene valores que no sean orígenes HTTPS exactos. El health check de Render debe apuntar a `/api/salud`.
5. Despliega y verifica `https://<servicio>.onrender.com/api/salud` y `https://<servicio>.onrender.com/api/productos`.

### Frontend PWA en Vercel

1. Importa el mismo repositorio en Vercel y configura **Root Directory** como `frontend`. Deja el comando de build como `npm run build` y el directorio de salida como `dist` (ya declarados en `frontend/vercel.json`).
2. En **Settings → Environment Variables**, configura para Production:
   - `API_BASE_URL`: `https://ev-parcial-hotel-incontrastable-oscategui.onrender.com`, sin `/api` ni rutas.
   - `SUPABASE_URL`: Project URL HTTPS de Supabase.
   - `SUPABASE_PUBLISHABLE_KEY`: publishable key de Supabase; es pública y se empaqueta en el frontend. Nunca uses aquí la `service_role` key ni la contraseña de PostgreSQL.
3. Guarda los valores y crea un nuevo deployment. Si usas un dominio propio, asígnalo a Production en Vercel.
4. Regresa a Render y asegúrate de que `FRONTEND_ORIGINS` incluya el dominio final HTTPS de Vercel y, si corresponde, el dominio propio. Redepliega la API para aplicar el cambio.
5. En Supabase, abre **Authentication → URL Configuration**: establece `https://evparcialhotelincontrastableoscateg-six.vercel.app` como **Site URL** y añade `https://evparcialhotelincontrastableoscateg-six.vercel.app/**` a **Redirect URLs**. Conserva los redirects locales solo si aún los necesitas.
6. Para recuperar una contraseña, el usuario solicita el enlace desde **¿Olvidaste tu contraseña?** en el acceso del sitio o del panel admin. Supabase devuelve al origen configurado; la aplicación abre el formulario para establecer la contraseña nueva. Solicita el enlace desde el dominio de producción y úsalo una sola vez antes de que expire.

El frontend incluye manifest, icono SVG y service worker para instalación PWA en navegadores compatibles. Debe servirse por HTTPS (localhost también se considera seguro durante desarrollo). El service worker almacena solo la estructura estática; no almacena respuestas de la API ni habilita reservas/login sin conexión.

### Verificación posterior al despliegue

- Abre `https://<dominio-frontend>/`, entra a habitaciones, registra sesión y prueba el panel admin.
- Comprueba `https://<dominio-api>/api/salud` y `/api/productos`.
- Desde el navegador, verifica que las llamadas del frontend a la API pasan CORS. El origen del encabezado `Access-Control-Allow-Origin` debe coincidir con el dominio frontend exacto.
- Prueba reserva de cliente, persistencia en Supabase y acceso admin; confirma también que una cuenta cliente obtiene `403` en rutas administrativas.
- En Android/Chrome, usa **Instalar aplicación** o **Añadir a pantalla de inicio** una vez que el frontend esté en HTTPS.
- No aceptes reservas reales hasta implementar y probar disponibilidad por cruce de fechas, límites antiabuso, monitoreo y respaldo/restauración de la base de producción. Los pagos y obligaciones de privacidad/consumidor también requieren definición antes de operar comercialmente.

## Alcance del login implementado

- Los clientes se registran/inician sesión con correo y contraseña mediante Supabase Auth.
- El acceso del sitio y el panel admin permiten solicitar un enlace de recuperación; el formulario de cambio de contraseña se abre al regresar desde el correo.
- Para registrar una reserva se exige una sesión válida. La API verifica el JWT y asocia la reserva con `auth_user_id`.
- Cada cliente autenticado puede consultar solo sus propias solicitudes mediante `GET /api/reservas/propias` o `GET /api/reservas/propias/{id}`. La API obtiene el UUID del token validado y filtra por `auth_user_id`; nunca acepta un identificador de propietario enviado por el navegador. El listado general y las solicitudes ajenas requieren rol `admin`.
- En el sitio, el acceso autenticado muestra **Mis reservas**; el panel incluye únicamente las solicitudes asociadas a esa sesión.
- Los usuarios nuevos reciben el rol `customer` automáticamente. Para designar administradores, actualiza el rol en `public.user_roles` desde SQL Editor después del registro; nunca se ofrece como opción al usuario.
- Para asignar un administrador a una cuenta concreta desde SQL Editor, sustituye el correo por el de esa cuenta:
  ```sql
  UPDATE public.user_roles
  SET role = 'admin'
  WHERE user_id = (SELECT id FROM auth.users WHERE email = 'admin@tu-dominio.com');
  ```
- Ejecuta la consulta solo después de registrar esa cuenta y comprueba que actualizó una fila. No asignes este rol a cuentas de clientes. La API consulta el rol en la base de datos en cada operación administrativa, así que cambiarlo o quitarlo tiene efecto inmediato.
- Inicia sesión con esa cuenta en `frontend/admin.html` (localmente `http://localhost:5173/admin.html`). La sesión de Supabase por sí sola no concede privilegios: la API responde `401` sin sesión y `403` a una cuenta autenticada que no tenga rol `admin`.
- El panel permite crear, editar y eliminar habitaciones, y listar, editar y eliminar reservas. La API también expone `GET /api/reservas/{id}` solo para administradores. Para enviar solicitudes a mano, usa `backend/HotelIncontrastable.Api/HotelIncontrastable.Api.http` y pega los access tokens solo en tu entorno local; no guardes tokens en el repositorio.
- En producción, añade el dominio del panel a `FRONTEND_ORIGINS` en Render y a **Authentication → URL Configuration → Redirect URLs** en Supabase antes de desplegar.
- Mantén activa la confirmación de correo en proyectos reales; si está activada, el usuario debe confirmar su correo antes de iniciar sesión.
- El login no otorga permisos de administrador. La eliminación de una habitación con reservas activas responde `409 Conflict`; tampoco se comprueba disponibilidad por solapamiento de fechas ni se procesan pagos.

## Límites actuales

- Los `GET` del catálogo siguen siendo públicos; `POST /api/reservas` requiere autenticación. Las reservas guardan un resumen del precio al momento de crearse.
- El contador `reservas_activas` conserva el comportamiento actual; el sistema no comprueba disponibilidad por solapamiento de fechas ni procesa pagos.
- El endpoint de reservas autenticado todavía no tiene límite de frecuencia. Antes de recibir tráfico real amplio, agrega controles antiabuso.
- El catálogo de demostración se siembra al arrancar si la tabla de habitaciones está vacía.
