# Informe de evidencias: implementación del CRUD

**Proyecto:** Hotel Incontrastable
**Fecha de revisión:** 28 de octubre de 2026
**Propósito:** explicar, con lenguaje sencillo y referencias al código, el paso del catálogo de solo lectura a la gestión de habitaciones y solicitudes de reserva.

> **Estado que conviene tener presente:** la implementación está en el código del repositorio y las compilaciones locales pasan, pero la revisión de los sitios públicos encontró que la versión nueva todavía no está desplegada. En Vercel, `/admin.html` responde `404`; en Render, `/api/reservas` responde `404`. Por eso, este informe distingue entre evidencia del código local y evidencia de producción; no presenta la funcionalidad nueva como si ya estuviera en línea.

## 1. Resumen para la exposición

Antes, la API permitía consultar las habitaciones y otros datos mediante solicitudes `GET`. El formulario de reserva mostraba una confirmación simulada: generaba un código en el navegador, pero no enviaba ni guardaba la solicitud.

Ahora, el código incorpora operaciones para **crear, consultar, editar y eliminar** habitaciones y reservas. Se agregó una pantalla de gestión en `admin.html`, y el formulario del sitio envía la solicitud a la API. El almacenamiento sigue siendo temporal: los registros se mantienen en memoria y se pierden al reiniciar el servidor. No se conectó Firebase en esta etapa.

| Antes | Ahora en el código del proyecto |
|---|---|
| La API de habitaciones atendía consultas `GET`. | Habitaciones: `GET`, `POST`, `PUT` y `DELETE`. |
| La reserva generaba una referencia demostrativa en el navegador. | Reservas: `GET`, `POST`, `PUT` y `DELETE`; el formulario crea una solicitud en la API. |
| No había una pantalla para mantener el catálogo o revisar solicitudes. | Se agregó una página de gestión para ambas entidades. |
| Los datos eran ejemplos definidos en el servicio de catálogo. | Los cambios se guardan en memoria durante la ejecución de la API. No son persistentes. |

## 2. Qué se implementó

### Habitaciones

Se añadieron operaciones para crear, editar y eliminar habitaciones, además de las consultas que ya existían. La API revisa los datos recibidos y evita eliminar una habitación que esté vinculada a una reserva.

**Para ubicar el código:** [ProductosController.cs](./backend/HotelIncontrastable.Api/Controllers/ProductosController.cs), cerca de las líneas 56–115.

```csharp
[HttpPost]
public IActionResult Crear([FromBody] HabitacionRequest solicitud)
{
    // Comprueba categoría y características antes de crear.
    var producto = catalogo.CrearProducto(CrearProducto(solicitud));
    return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, producto);
}

[HttpPut("{id:int}")]
public IActionResult Actualizar(int id, [FromBody] HabitacionRequest solicitud)
{
    var producto = catalogo.ActualizarProducto(id, CrearProducto(solicitud));
    return producto is null
        ? NotFound(new { error = $"No se encontró la habitación con identificador {id}." })
        : Ok(producto);
}

[HttpDelete("{id:int}")]
public IActionResult Eliminar(int id)
{
    if (!catalogo.EliminarProducto(id, out var tieneReservas))
    {
        if (tieneReservas)
        {
            return Conflict(new { error = "No se puede eliminar la habitación porque está asociada a una o más reservas." });
        }

        return NotFound(new { error = $"No se encontró la habitación con identificador {id}." });
    }

    return NoContent();
}
```

La solicitud de creación o edición se valida con límites para nombre, descripción, precio, capacidad, categoría y otros campos. Referencia: [HabitacionRequest.cs](./backend/HotelIncontrastable.Api/Models/HabitacionRequest.cs), líneas 5–31.

### Reservas

Se creó un controlador independiente con operaciones para registrar, consultar, actualizar y eliminar solicitudes.

**Para ubicar el código:** [ReservasController.cs](./backend/HotelIncontrastable.Api/Controllers/ReservasController.cs), líneas 8–65.

```csharp
[Route("api/reservas")]
public sealed class ReservasController(IHotelCatalog catalogo) : ControllerBase
{
    [HttpGet]
    public IActionResult Listar() => Ok(catalogo.ObtenerReservas());

    [HttpPost]
    public IActionResult Crear([FromBody] ReservaRequest solicitud)
    {
        var reserva = catalogo.CrearReserva(solicitud, out var error);
        return reserva is null
            ? BadRequest(new { error })
            : CreatedAtAction(nameof(Obtener), new { id = reserva.Id }, reserva);
    }
}
```

El resto del controlador contiene `PUT` y `DELETE`. Los datos necesarios (contacto, fechas, huéspedes e identificadores de habitaciones) se describen en [ReservaRequest.cs](./backend/HotelIncontrastable.Api/Models/ReservaRequest.cs), líneas 5–27.

### Almacenamiento y reglas

El catálogo mantiene las habitaciones y reservas en listas mientras el proceso de la API sigue activo. También valida que las fechas tengan orden correcto, que las habitaciones existan y que la cantidad de huéspedes no supere la capacidad elegida.

**Para ubicar el código:** [HotelCatalog.cs](./backend/HotelIncontrastable.Api/Services/HotelCatalog.cs), líneas 6–29 y 79–117 para habitaciones; líneas 195–307 para reservas y validaciones.

```csharp
private readonly List<Reserva> _reservas = [];

public Reserva? CrearReserva(ReservaRequest solicitud, out string? error)
{
    lock (_sync)
    {
        var validacion = ValidarReserva(solicitud);
        if (validacion is not null)
        {
            error = validacion;
            return null;
        }

        var id = _nextReservaId++;
        var reserva = CrearReservaDesdeSolicitud(id, solicitud);
        _reservas.Add(reserva);
        error = null;
        return reserva;
    }
}
```

**Consecuencia práctica:** reiniciar o reemplazar la instancia de Render borra los cambios. Una sola instancia de memoria tampoco es una solución para escalar entre varias instancias. La futura persistencia con Firebase sigue pendiente.

### Pantalla de gestión

La página nueva reúne formularios y tablas para las habitaciones y reservas. Desde allí se puede crear y seleccionar un registro para editarlo o eliminarlo.

**Para ubicarlo:** [admin.html](./frontend/admin.html), sección de habitaciones desde la línea 49 y sección de reservas desde la línea 78; comportamiento en [admin.js](./frontend/admin.js), especialmente `refreshData` (línea 125), `getRoomPayload` (línea 156), y los envíos de los formularios (líneas 226 y 242).

```js
await requestJson(id ? `/api/productos/${id}` : "/api/productos", {
  method: id ? "PUT" : "POST",
  body: JSON.stringify(getRoomPayload())
});
```

La página se incluye en el resultado de compilación del frontend desde [build.mjs](./frontend/scripts/build.mjs), línea 35.

> **[AÑADIR IMAGEN: pantalla de gestión con la tabla de habitaciones y sus botones Editar y Eliminar]**

> **[AÑADIR IMAGEN: formulario de creación o edición de habitación con datos de ejemplo no personales]**

> **[AÑADIR IMAGEN: tabla de solicitudes de reserva en la pantalla de gestión]**

### Formulario público de reserva

Antes, el navegador inventaba un código de demostración y la pantalla indicaba que no guardaba la reserva. Ahora, el formulario envía los datos a `POST /api/reservas` y presenta el código y total estimado que devuelve la API.

**Para ubicarlo:** [app.js](./frontend/app.js), función `submitBooking` desde la línea 563; envío a la API en la línea 598 y confirmación en las líneas siguientes.

```js
const reservation = await requestJson("/api/reservas", {
  method: "POST",
  body: JSON.stringify({
    nombreContacto: name,
    correo: email,
    productosIds: rooms.map(({ product }) => product.id),
    fechaEntrada: checkIn,
    fechaSalida: checkOut,
    huespedes: guests
  })
});
```

> **[AÑADIR IMAGEN: formulario público completado antes de enviar la solicitud]**

> **[AÑADIR IMAGEN: confirmación con código y total estimado después de registrar la solicitud]**

## 3. Revisión de integridad y pruebas realizadas

### Código local

- La compilación de la API con `dotnet build backend\HotelIncontrastable.Api\HotelIncontrastable.Api.csproj --no-restore` terminó correctamente: **0 errores y 0 advertencias**.
- La compilación del frontend con `npm run build` desde la carpeta `frontend` terminó correctamente e incluyó `admin.html` y `admin.js` en `frontend\dist`.
- `node --check app.js` y `node --check admin.js` no reportaron errores de sintaxis.
- `git diff --check` no encontró errores de espacios en los cambios.
- La prueba local de la API recorrió crear, listar, editar y eliminar para ambas entidades; también verificó que una habitación vinculada a una reserva no se pudiera borrar.
- En el navegador local, el formulario público registró una solicitud y mostró la confirmación devuelta por la API.
- No se encontró un proyecto de pruebas automatizadas en el repositorio. Las verificaciones descritas son compilaciones y pruebas de flujo realizadas durante esta revisión.

> **[AÑADIR IMAGEN: resultado de `dotnet build` con compilación correcta]**

> **[AÑADIR IMAGEN: resultado de `npm run build` desde `frontend`]**

### Producción: Render y Vercel

La comprobación pública se hizo el **28 de octubre de 2026**. Los sitios responden, pero sus rutas muestran que aún sirven la versión anterior:

| Comprobación | Resultado observado |
|---|---|
| Portada de la API en Render | [Abrir API](https://ev-parcial-hotel-incontrastable-oscategui.onrender.com/) — `200 OK`; la documentación pública todavía enumera las rutas anteriores, sin `/api/reservas`. |
| Salud de la API en Render (`/api/salud`) | [Abrir estado](https://ev-parcial-hotel-incontrastable-oscategui.onrender.com/api/salud) — `200 OK`; confirma que el servicio está activo y declara que usa datos de ejemplo en memoria. |
| Lectura de reservas en Render (`/api/reservas`) | [Abrir ruta](https://ev-parcial-hotel-incontrastable-oscategui.onrender.com/api/reservas) — `404 Not Found`; la nueva ruta aún no está publicada. |
| Página de gestión en Vercel (`/admin.html`) | [Abrir página](https://evparcialhotelincontrastableoscateg-six.vercel.app/admin.html) — `404 Not Found`; la nueva página aún no está publicada. |
| CORS desde el origen Vercel hacia Render | La comprobación previa respondió `204` y permitió el origen Vercel con el método `POST`. |
| Configuración pública del frontend | `config.js` apunta a la API de Render esperada. |

**Conclusión para el despliegue:** antes de tomar capturas de la gestión funcionando en los dominios públicos, hay que desplegar esta versión del backend en Render y esta versión del frontend en Vercel. Después, volver a comprobar `/api/reservas` y `/admin.html`.

> **[AÑADIR IMAGEN: despliegue completado del backend actualizado en Render]**

> **[AÑADIR IMAGEN: despliegue completado del frontend actualizado en Vercel]**

> **[AÑADIR IMAGEN: `/api/salud` y `/api/reservas` respondiendo desde la API publicada; no usar la captura actual del 404 de `/api/reservas` como evidencia de éxito]**

> **[AÑADIR IMAGEN: página `/admin.html` en el dominio público después del despliegue; no usar la captura actual del 404 como evidencia de éxito]**

## 4. Consideraciones importantes para presentar

1. **Los datos son temporales.** El CRUD demuestra el flujo, pero no sustituye una base de datos. Se perderán al reiniciar la API.
2. **La pantalla de gestión no tiene login.** Como se decidió para esta etapa, la API y la pantalla son públicas. Cualquier visitante puede modificar habitaciones y consultar, cambiar o borrar solicitudes, incluidos sus nombres y correos. No ingresar datos reales ni presentar esto como listo para información de clientes.
3. **La solicitud no confirma una habitación.** Se guarda una solicitud de demostración y calcula un total estimado, pero no comprueba disponibilidad por fechas ni procesa pagos.
4. **La versión pública está pendiente de actualización.** La evidencia del código y las pruebas locales sí demuestra la implementación; las capturas de Render y Vercel deben actualizarse después del nuevo despliegue.

## 5. Nota sobre el estado previo del repositorio

Al comenzar esta revisión, Git ya mostraba como eliminados `README.md` e `INFORME_TECNICO_HOTEL_INCONTRASTABLE.md`, además de otros cambios ajenos al informe. Se conservaron tal como estaban; no se restauraron ni se incluyeron como parte del CRUD.
