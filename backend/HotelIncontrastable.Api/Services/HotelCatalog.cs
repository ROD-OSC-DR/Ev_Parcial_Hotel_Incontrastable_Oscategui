using System.Globalization;
using System.Text.Json;
using Google.Cloud.Firestore;
using HotelIncontrastable.Api.Models;

namespace HotelIncontrastable.Api.Services;

public sealed class HotelCatalog(FirestoreDb firestore) : IHotelCatalog
{
    private const string HabitacionesCollection = "habitaciones";
    private const string ReservasCollection = "reservas";
    private const string SistemaCollection = "_sistema";
    private const string SecuenciasDocument = "secuencias";

    private static readonly IReadOnlyList<Producto> HabitacionesIniciales =
    [
        new(1, "Habitación Andina", "Un refugio acogedor con detalles inspirados en la sierra central.", 149m, 2, 24, "1 cama doble", 1,
            ["Wi-Fi", "Baño privado", "Escritorio"], "https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1200&q=85", true),
        new(2, "Doble Mantaro", "Luz natural, tonos cálidos y una vista serena para dos.", 189m, 2, 28, "1 cama queen", 2,
            ["Wi-Fi", "Baño privado", "Desayuno incluido"], "https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1200&q=85", true),
        new(3, "Suite Huaytapallana", "Una suite amplia para disfrutar una estadía especial en Huancayo.", 329m, 2, 42, "1 cama king", 3,
            ["Wi-Fi", "Baño privado", "Sala de estar", "Desayuno incluido"], "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=85", true),
        new(4, "Familiar Incontrastable", "Un ambiente cómodo para compartir el viaje en familia.", 349m, 4, 55, "1 cama queen y 2 camas individuales", 4,
            ["Wi-Fi", "Baño privado", "Minibar"], "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1200&q=85", true),
        new(5, "Habitación Ejecutiva", "Un espacio funcional y silencioso para combinar trabajo y descanso.", 219m, 2, 32, "1 cama queen", 2,
            ["Wi-Fi", "Baño privado", "Escritorio", "Desayuno incluido"], "https://images.unsplash.com/photo-1590490359683-658d3d23f972?auto=format&fit=crop&w=1200&q=85", false),
        new(6, "Suite Valle del Mantaro", "Amplitud, confort y un rincón de descanso para una estadía relajada.", 389m, 3, 52, "1 cama king y 1 sofá cama", 3,
            ["Wi-Fi", "Baño privado", "Sala de estar", "Minibar"], "https://images.unsplash.com/photo-1595576508898-0ad5c879a061?auto=format&fit=crop&w=1200&q=85", false),
        new(7, "Triple Confort", "Una alternativa práctica para viajar con amigos o en familia.", 259m, 3, 38, "3 camas individuales", 1,
            ["Wi-Fi", "Baño privado", "Escritorio"], "https://images.unsplash.com/photo-1631049307264-da0ec9d70304?auto=format&fit=crop&w=1200&q=85", false),
        new(8, "Doble Huanca", "Un espacio cálido con comodidades para recargar energías.", 199m, 2, 30, "2 camas individuales", 2,
            ["Wi-Fi", "Baño privado", "Desayuno incluido"], "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1200&q=85", false)
    ];

    private static readonly IReadOnlyList<Categoria> Categorias =
    [
        new(1, "Clásicas", "Comodidad esencial para una escapada tranquila."),
        new(2, "Superiores", "Más espacio y detalles para descansar mejor."),
        new(3, "Suites", "Ambientes amplios con una experiencia especial."),
        new(4, "Familiares", "Espacio pensado para viajar y compartir.")
    ];

    private static readonly IReadOnlyList<ServicioHotel> Servicios =
    [
        new(1, "Desayuno regional", "Empieza el día con una selección de sabores de la región.", "☕", false),
        new(2, "Wi-Fi de alta velocidad", "Conexión disponible en las habitaciones y áreas comunes.", "⌁", true),
        new(3, "Estacionamiento", "Espacio sujeto a disponibilidad durante tu estadía.", "⌖", false),
        new(4, "Recepción 24 horas", "Acompañamiento para consultas y orientación local.", "◷", true),
        new(5, "Traslado al centro", "Coordina un traslado de demostración al centro de Huancayo.", "↗", false),
        new(6, "Sala de reuniones", "Un espacio versátil para reuniones y encuentros.", "▦", false)
    ];

    private static readonly IReadOnlyList<Promocion> Promociones =
    [
        new(1, "Bienvenida Incontrastable", "Ahorra en una selección de habitaciones clásicas y superiores.", "HOLA15", 15, [1, 2, 5, 8], true),
        new(2, "Escapada entre montañas", "Un descuento especial para descansar en nuestras suites.", "SIERRA10", 10, [3, 6], true),
        new(3, "Viaje en familia", "Disfruta un precio especial en habitaciones para compartir.", "FAMILIA12", 12, [4, 7], true)
    ];

    private CollectionReference Habitaciones => firestore.Collection(HabitacionesCollection);
    private CollectionReference Reservas => firestore.Collection(ReservasCollection);
    private DocumentReference Secuencias => firestore.Collection(SistemaCollection).Document(SecuenciasDocument);

    public async Task InicializarAsync()
    {
        await firestore.RunTransactionAsync(async transaccion =>
        {
            var habitacionesExistentes = await transaccion.GetSnapshotAsync(Habitaciones.Limit(1));
            if (habitacionesExistentes.Count > 0)
            {
                return false;
            }

            foreach (var producto in HabitacionesIniciales)
            {
                transaccion.Set(Habitaciones.Document(IdDocumento(producto.Id)), CrearDocumentoHabitacion(producto, 0));
            }

            return true;
        });

        await InicializarSecuenciasAsync();
    }

    public async Task VerificarConexionAsync()
    {
        await Habitaciones.Limit(1).GetSnapshotAsync();
    }

    public IReadOnlyList<Categoria> ObtenerCategorias() => Categorias;

    public IReadOnlyList<ServicioHotel> ObtenerServicios() => Servicios;

    public IReadOnlyList<Promocion> ObtenerPromociones(int? productoId = null)
    {
        var activas = Promociones.Where(promocion => promocion.Activa);
        if (productoId is not null)
        {
            activas = activas.Where(promocion => promocion.ProductosIds.Contains(productoId.Value));
        }

        return activas.ToArray();
    }

    public async Task<Producto?> ObtenerProductoAsync(int id)
    {
        var snapshot = await Habitaciones.Document(IdDocumento(id)).GetSnapshotAsync();
        return snapshot.Exists ? LeerHabitacion(snapshot) : null;
    }

    public async Task<Producto> CrearProductoAsync(Producto producto)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var secuencias = await transaccion.GetSnapshotAsync(Secuencias);
            var id = LeerEntero(secuencias.ToDictionary(), "siguienteHabitacionId");
            var nuevo = producto with { Id = id };

            transaccion.Set(Habitaciones.Document(IdDocumento(id)), CrearDocumentoHabitacion(nuevo, 0));
            transaccion.Set(Secuencias, CrearDocumentoSecuencias(
                id + 1,
                LeerEntero(secuencias.ToDictionary(), "siguienteReservaId")));
            return nuevo;
        });
    }

    public async Task<Producto?> ActualizarProductoAsync(int id, Producto producto)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var referencia = Habitaciones.Document(IdDocumento(id));
            var snapshot = await transaccion.GetSnapshotAsync(referencia);
            if (!snapshot.Exists)
            {
                return null;
            }

            var datos = snapshot.ToDictionary();
            var actualizado = producto with { Id = id };
            transaccion.Set(referencia, CrearDocumentoHabitacion(
                actualizado,
                LeerEnteroOpcional(datos, "reservasActivas")));
            return actualizado;
        });
    }

    public async Task<(bool Eliminada, bool TieneReservas)> EliminarProductoAsync(int id)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var referencia = Habitaciones.Document(IdDocumento(id));
            var snapshot = await transaccion.GetSnapshotAsync(referencia);
            if (!snapshot.Exists)
            {
                return (false, false);
            }

            var tieneReservas = LeerEnteroOpcional(snapshot.ToDictionary(), "reservasActivas") > 0;
            if (tieneReservas)
            {
                return (false, true);
            }

            transaccion.Delete(referencia);
            return (true, false);
        });
    }

    public async Task<ResultadoPaginado<Producto>> BuscarProductosAsync(
        string? q,
        int? categoriaId,
        int? huespedes,
        decimal? precioMin,
        decimal? precioMax,
        string? orden,
        int pagina,
        int tamanoPagina)
    {
        var snapshot = await Habitaciones.GetSnapshotAsync();
        IEnumerable<Producto> consulta = snapshot.Documents.Select(LeerHabitacion);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var termino = q.Trim();
            consulta = consulta.Where(producto =>
                producto.Nombre.Contains(termino, StringComparison.CurrentCultureIgnoreCase) ||
                producto.Descripcion.Contains(termino, StringComparison.CurrentCultureIgnoreCase));
        }

        if (categoriaId is not null)
        {
            consulta = consulta.Where(producto => producto.CategoriaId == categoriaId.Value);
        }

        if (huespedes is not null)
        {
            consulta = consulta.Where(producto => producto.Capacidad >= huespedes.Value);
        }

        if (precioMin is not null)
        {
            consulta = consulta.Where(producto => producto.PrecioPorNoche >= precioMin.Value);
        }

        if (precioMax is not null)
        {
            consulta = consulta.Where(producto => producto.PrecioPorNoche <= precioMax.Value);
        }

        consulta = orden?.ToLowerInvariant() switch
        {
            "precio-asc" => consulta.OrderBy(producto => producto.PrecioPorNoche),
            "precio-desc" => consulta.OrderByDescending(producto => producto.PrecioPorNoche),
            "capacidad-desc" => consulta.OrderByDescending(producto => producto.Capacidad),
            _ => consulta.OrderByDescending(producto => producto.Destacado).ThenBy(producto => producto.PrecioPorNoche)
        };

        var lista = consulta.ToArray();
        var items = lista.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToArray();
        var totalPaginas = (int)Math.Ceiling(lista.Length / (double)tamanoPagina);
        return new ResultadoPaginado<Producto>(items, lista.Length, pagina, tamanoPagina, totalPaginas);
    }

    public async Task<IReadOnlyList<Reserva>> ObtenerReservasAsync()
    {
        var snapshot = await Reservas.GetSnapshotAsync();
        return snapshot.Documents
            .Select(LeerReserva)
            .OrderByDescending(reserva => reserva.CreadaUtc)
            .ToArray();
    }

    public async Task<Reserva?> ObtenerReservaAsync(int id)
    {
        var snapshot = await Reservas.Document(IdDocumento(id)).GetSnapshotAsync();
        return snapshot.Exists ? LeerReserva(snapshot) : null;
    }

    public async Task<(Reserva? Reserva, string? Error)> CrearReservaAsync(ReservaRequest solicitud)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var ids = solicitud.ProductosIds.Distinct().Order().ToArray();
            var habitaciones = await LeerHabitacionesParaTransaccionAsync(transaccion, ids);
            var error = ValidarReserva(solicitud, habitaciones);
            if (error is not null)
            {
                return ((Reserva?)null, error);
            }

            var secuencias = await transaccion.GetSnapshotAsync(Secuencias);
            var datosSecuencias = secuencias.ToDictionary();
            var id = LeerEntero(datosSecuencias, "siguienteReservaId");
            var reserva = CrearReserva(id, solicitud, habitaciones.Values);

            foreach (var (productoId, (habitacion, reservasActivas)) in habitaciones)
            {
                transaccion.Set(
                    Habitaciones.Document(IdDocumento(productoId)),
                    CrearDocumentoHabitacion(habitacion, reservasActivas + 1));
            }

            transaccion.Set(Reservas.Document(IdDocumento(id)), CrearDocumentoReserva(reserva));
            transaccion.Set(Secuencias, CrearDocumentoSecuencias(
                LeerEntero(datosSecuencias, "siguienteHabitacionId"),
                id + 1));
            return (reserva, (string?)null);
        });
    }

    public async Task<(Reserva? Reserva, string? Error)> ActualizarReservaAsync(int id, ReservaRequest solicitud)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var referenciaReserva = Reservas.Document(IdDocumento(id));
            var snapshotReserva = await transaccion.GetSnapshotAsync(referenciaReserva);
            if (!snapshotReserva.Exists)
            {
                return ((Reserva?)null, (string?)null);
            }

            var reservaAnterior = LeerReserva(snapshotReserva);
            var ids = reservaAnterior.ProductosIds
                .Concat(solicitud.ProductosIds)
                .Distinct()
                .Order()
                .ToArray();
            var habitaciones = await LeerHabitacionesParaTransaccionAsync(transaccion, ids);
            var error = ValidarReserva(solicitud, habitaciones);
            if (error is not null)
            {
                return ((Reserva?)null, error);
            }

            var mismosProductosYFechas =
                reservaAnterior.ProductosIds.Order().SequenceEqual(solicitud.ProductosIds.Order()) &&
                reservaAnterior.FechaEntrada == solicitud.FechaEntrada &&
                reservaAnterior.FechaSalida == solicitud.FechaSalida;
            var nuevaReserva = mismosProductosYFechas
                ? reservaAnterior with
                {
                    NombreContacto = solicitud.NombreContacto.Trim(),
                    Correo = solicitud.Correo.Trim(),
                    Huespedes = solicitud.Huespedes
                }
                : CrearReserva(id, solicitud, habitaciones.Values) with
                {
                    Codigo = reservaAnterior.Codigo,
                    CreadaUtc = reservaAnterior.CreadaUtc
                };

            var idsAnteriores = reservaAnterior.ProductosIds.ToHashSet();
            var idsNuevos = solicitud.ProductosIds.ToHashSet();
            foreach (var (productoId, (habitacion, reservasActivas)) in habitaciones)
            {
                var variacion = (idsNuevos.Contains(productoId) ? 1 : 0) -
                                (idsAnteriores.Contains(productoId) ? 1 : 0);
                if (variacion != 0)
                {
                    transaccion.Set(
                        Habitaciones.Document(IdDocumento(productoId)),
                        CrearDocumentoHabitacion(habitacion, reservasActivas + variacion));
                }
            }

            transaccion.Set(referenciaReserva, CrearDocumentoReserva(nuevaReserva));
            return (nuevaReserva, (string?)null);
        });
    }

    public async Task<bool> EliminarReservaAsync(int id)
    {
        return await firestore.RunTransactionAsync(async transaccion =>
        {
            var referenciaReserva = Reservas.Document(IdDocumento(id));
            var snapshotReserva = await transaccion.GetSnapshotAsync(referenciaReserva);
            if (!snapshotReserva.Exists)
            {
                return false;
            }

            var reserva = LeerReserva(snapshotReserva);
            var habitaciones = await LeerHabitacionesParaTransaccionAsync(transaccion, reserva.ProductosIds);
            foreach (var (productoId, (habitacion, reservasActivas)) in habitaciones)
            {
                transaccion.Set(
                    Habitaciones.Document(IdDocumento(productoId)),
                    CrearDocumentoHabitacion(habitacion, Math.Max(0, reservasActivas - 1)));
            }

            transaccion.Delete(referenciaReserva);
            return true;
        });
    }

    private async Task InicializarSecuenciasAsync()
    {
        var snapshotSecuencias = await Secuencias.GetSnapshotAsync();
        if (snapshotSecuencias.Exists)
        {
            return;
        }

        var habitaciones = await Habitaciones.GetSnapshotAsync();
        var siguienteHabitacionId = MaximoId(habitaciones.Documents) + 1;
        var reservas = await Reservas.GetSnapshotAsync();
        var siguienteReservaId = MaximoId(reservas.Documents) + 1;

        await firestore.RunTransactionAsync(async transaccion =>
        {
            var actual = await transaccion.GetSnapshotAsync(Secuencias);
            if (!actual.Exists)
            {
                transaccion.Set(Secuencias, CrearDocumentoSecuencias(siguienteHabitacionId, siguienteReservaId));
            }
        });
    }

    private async Task<Dictionary<int, (Producto Producto, int ReservasActivas)>> LeerHabitacionesParaTransaccionAsync(
        Transaction transaccion,
        IEnumerable<int> ids)
    {
        var resultado = new Dictionary<int, (Producto, int)>();
        foreach (var id in ids.Distinct())
        {
            var snapshot = await transaccion.GetSnapshotAsync(Habitaciones.Document(IdDocumento(id)));
            if (snapshot.Exists)
            {
                var datos = snapshot.ToDictionary();
                resultado[id] = (LeerHabitacion(datos), LeerEnteroOpcional(datos, "reservasActivas"));
            }
        }

        return resultado;
    }

    private static string? ValidarReserva(
        ReservaRequest solicitud,
        IReadOnlyDictionary<int, (Producto Producto, int ReservasActivas)> habitaciones)
    {
        if (solicitud.FechaSalida <= solicitud.FechaEntrada)
        {
            return "La fecha de salida debe ser posterior a la fecha de llegada.";
        }

        if (solicitud.ProductosIds.Length == 0 ||
            solicitud.ProductosIds.Any(id => id < 1) ||
            solicitud.ProductosIds.Distinct().Count() != solicitud.ProductosIds.Length)
        {
            return "Selecciona al menos una habitación y no repitas identificadores.";
        }

        var seleccionadas = solicitud.ProductosIds
            .Where(habitaciones.ContainsKey)
            .Select(id => habitaciones[id].Producto)
            .ToArray();
        if (seleccionadas.Length != solicitud.ProductosIds.Length)
        {
            return "Una o más habitaciones seleccionadas no existen.";
        }

        if (solicitud.Huespedes > seleccionadas.Sum(producto => producto.Capacidad))
        {
            return "La cantidad de huéspedes supera la capacidad de las habitaciones seleccionadas.";
        }

        return null;
    }

    private Reserva CrearReserva(
        int id,
        ReservaRequest solicitud,
        IEnumerable<(Producto Producto, int ReservasActivas)> habitaciones)
    {
        var seleccionadas = habitaciones
            .Select(item => item.Producto)
            .Where(producto => solicitud.ProductosIds.Contains(producto.Id))
            .ToArray();
        var detalles = seleccionadas.Select(producto =>
        {
            var descuento = ObtenerPromociones(producto.Id)
                .Select(promocion => promocion.PorcentajeDescuento)
                .DefaultIfEmpty(0)
                .Max();
            var precioAplicado = RedondearMoneda(producto.PrecioPorNoche * (1 - descuento / 100m));
            return new DetalleReserva(producto.Id, producto.Nombre, producto.PrecioPorNoche, descuento, precioAplicado);
        }).ToArray();
        var noches = solicitud.FechaSalida.DayNumber - solicitud.FechaEntrada.DayNumber;
        var total = RedondearMoneda(detalles.Sum(detalle => detalle.PrecioAplicadoPorNoche) * noches);

        return new Reserva(
            id,
            $"HI-DEMO-{id:D5}",
            solicitud.NombreContacto.Trim(),
            solicitud.Correo.Trim(),
            solicitud.ProductosIds.ToArray(),
            solicitud.FechaEntrada,
            solicitud.FechaSalida,
            solicitud.Huespedes,
            total,
            DateTimeOffset.UtcNow,
            detalles);
    }

    private static Dictionary<string, object> CrearDocumentoHabitacion(Producto producto, int reservasActivas) => new()
    {
        ["id"] = (long)producto.Id,
        ["nombre"] = producto.Nombre,
        ["descripcion"] = producto.Descripcion,
        ["precioPorNocheCentavos"] = ACentavos(producto.PrecioPorNoche),
        ["capacidad"] = (long)producto.Capacidad,
        ["metrosCuadrados"] = (long)producto.MetrosCuadrados,
        ["tipoCama"] = producto.TipoCama,
        ["categoriaId"] = (long)producto.CategoriaId,
        ["caracteristicas"] = producto.Caracteristicas.ToArray(),
        ["imagenUrl"] = producto.ImagenUrl,
        ["destacado"] = producto.Destacado,
        ["reservasActivas"] = (long)reservasActivas
    };

    private static Dictionary<string, object> CrearDocumentoReserva(Reserva reserva) => new()
    {
        ["id"] = (long)reserva.Id,
        ["codigo"] = reserva.Codigo,
        ["nombreContacto"] = reserva.NombreContacto,
        ["correo"] = reserva.Correo,
        ["productosIds"] = reserva.ProductosIds.Select(id => (long)id).ToArray(),
        ["fechaEntrada"] = reserva.FechaEntrada.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["fechaSalida"] = reserva.FechaSalida.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["huespedes"] = (long)reserva.Huespedes,
        ["totalEstimadoCentavos"] = ACentavos(reserva.TotalEstimado),
        ["detalleProductosJson"] = JsonSerializer.Serialize(reserva.DetalleProductos),
        ["creadaUtc"] = Timestamp.FromDateTimeOffset(reserva.CreadaUtc)
    };

    private static Dictionary<string, object> CrearDocumentoSecuencias(int siguienteHabitacionId, int siguienteReservaId) => new()
    {
        ["siguienteHabitacionId"] = (long)siguienteHabitacionId,
        ["siguienteReservaId"] = (long)siguienteReservaId
    };

    private static Producto LeerHabitacion(DocumentSnapshot snapshot) => LeerHabitacion(snapshot.ToDictionary());

    private static Producto LeerHabitacion(IDictionary<string, object> datos) => new(
        LeerEntero(datos, "id"),
        LeerTexto(datos, "nombre"),
        LeerTexto(datos, "descripcion"),
        DesdeCentavos(LeerEntero64(datos, "precioPorNocheCentavos")),
        LeerEntero(datos, "capacidad"),
        LeerEntero(datos, "metrosCuadrados"),
        LeerTexto(datos, "tipoCama"),
        LeerEntero(datos, "categoriaId"),
        LeerListaTexto(datos, "caracteristicas"),
        LeerTexto(datos, "imagenUrl"),
        LeerBooleano(datos, "destacado"));

    private static Reserva LeerReserva(DocumentSnapshot snapshot)
    {
        var datos = snapshot.ToDictionary();
        var fechaCreacion = (Timestamp)datos["creadaUtc"];
        var detalles = JsonSerializer.Deserialize<DetalleReserva[]>(LeerTexto(datos, "detalleProductosJson"))
            ?? throw new InvalidDataException("El detalle de precios guardado en Firestore no es válido.");

        return new Reserva(
            LeerEntero(datos, "id"),
            LeerTexto(datos, "codigo"),
            LeerTexto(datos, "nombreContacto"),
            LeerTexto(datos, "correo"),
            LeerListaEnteros(datos, "productosIds"),
            DateOnly.ParseExact(LeerTexto(datos, "fechaEntrada"), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateOnly.ParseExact(LeerTexto(datos, "fechaSalida"), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            LeerEntero(datos, "huespedes"),
            DesdeCentavos(LeerEntero64(datos, "totalEstimadoCentavos")),
            fechaCreacion.ToDateTimeOffset(),
            detalles);
    }

    private static int MaximoId(IEnumerable<DocumentSnapshot> documentos) =>
        documentos.Select(documento =>
        {
            var ultimoSegmento = documento.Reference.Id;
            return int.TryParse(ultimoSegmento, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                ? id
                : LeerEntero(documento.ToDictionary(), "id");
        }).DefaultIfEmpty(0).Max();

    private static int LeerEntero(IDictionary<string, object> datos, string campo) =>
        Convert.ToInt32(datos[campo], CultureInfo.InvariantCulture);

    private static long LeerEntero64(IDictionary<string, object> datos, string campo) =>
        Convert.ToInt64(datos[campo], CultureInfo.InvariantCulture);

    private static int LeerEnteroOpcional(IDictionary<string, object> datos, string campo) =>
        datos.TryGetValue(campo, out var valor)
            ? Convert.ToInt32(valor, CultureInfo.InvariantCulture)
            : 0;

    private static string LeerTexto(IDictionary<string, object> datos, string campo) =>
        datos[campo] as string
        ?? throw new InvalidDataException($"El campo '{campo}' de Firestore no contiene texto.");

    private static bool LeerBooleano(IDictionary<string, object> datos, string campo) =>
        datos.TryGetValue(campo, out var valor) && Convert.ToBoolean(valor, CultureInfo.InvariantCulture);

    private static IReadOnlyList<string> LeerListaTexto(IDictionary<string, object> datos, string campo)
    {
        if (datos[campo] is not System.Collections.IEnumerable elementos)
        {
            throw new InvalidDataException($"El campo '{campo}' de Firestore no contiene una lista.");
        }

        return elementos.Cast<object>()
            .Select(elemento => elemento as string
                ?? throw new InvalidDataException($"La lista '{campo}' contiene un valor que no es texto."))
            .ToArray();
    }

    private static IReadOnlyList<int> LeerListaEnteros(IDictionary<string, object> datos, string campo)
    {
        if (datos[campo] is not System.Collections.IEnumerable elementos)
        {
            throw new InvalidDataException($"El campo '{campo}' de Firestore no contiene una lista.");
        }

        return elementos.Cast<object>()
            .Select(elemento => Convert.ToInt32(elemento, CultureInfo.InvariantCulture))
            .ToArray();
    }

    private static long ACentavos(decimal importe) =>
        decimal.ToInt64(decimal.Round(importe * 100m, 0, MidpointRounding.AwayFromZero));

    private static decimal DesdeCentavos(long centavos) => centavos / 100m;

    private static decimal RedondearMoneda(decimal importe) =>
        decimal.Round(importe, 2, MidpointRounding.AwayFromZero);

    private static string IdDocumento(int id) => id.ToString(CultureInfo.InvariantCulture);
}
