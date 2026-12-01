using System.Globalization;
using System.Text.Json;
using HotelIncontrastable.Api.Models;
using Npgsql;

namespace HotelIncontrastable.Api.Services;

public sealed class HotelCatalog(NpgsqlDataSource dataSource) : IHotelCatalog
{
    private const string HabitacionColumns =
        "id, nombre, descripcion, precio_por_noche_centavos, capacidad, metros_cuadrados, tipo_cama, categoria_id, caracteristicas, imagen_url, destacado";

    private const string ReservaColumns =
        "id, codigo, nombre_contacto, correo, productos_ids, fecha_entrada, fecha_salida, huespedes, total_estimado_centavos, creada_utc, detalle_productos";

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

    public async Task InicializarAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using var lockCommand = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('hotel-incontrastable-seed'));",
            connection,
            transaction);
        await lockCommand.ExecuteNonQueryAsync();

        await using var checkCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM public.habitaciones LIMIT 1);",
            connection,
            transaction);
        if (Convert.ToBoolean(await checkCommand.ExecuteScalarAsync(), CultureInfo.InvariantCulture))
        {
            await transaction.CommitAsync();
            return;
        }

        foreach (var producto in HabitacionesIniciales)
        {
            await using var insertCommand = new NpgsqlCommand(
                """
                INSERT INTO public.habitaciones
                    (id, nombre, descripcion, precio_por_noche_centavos, capacidad, metros_cuadrados,
                     tipo_cama, categoria_id, caracteristicas, imagen_url, destacado, reservas_activas)
                VALUES
                    (@id, @nombre, @descripcion, @precio_centavos, @capacidad, @metros_cuadrados,
                     @tipo_cama, @categoria_id, @caracteristicas, @imagen_url, @destacado, 0);
                """,
                connection,
                transaction);
            insertCommand.Parameters.AddWithValue("id", producto.Id);
            AddProductoParameters(insertCommand, producto);
            await insertCommand.ExecuteNonQueryAsync();
        }

        await using var sequenceCommand = new NpgsqlCommand(
            """
            SELECT setval(
                pg_get_serial_sequence('public.habitaciones', 'id'),
                (SELECT MAX(id) FROM public.habitaciones),
                true);
            """,
            connection,
            transaction);
        await sequenceCommand.ExecuteScalarAsync();
        await transaction.CommitAsync();
    }

    public async Task VerificarConexionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1;", connection);
        await command.ExecuteScalarAsync(cancellationToken);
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

    public async Task<Producto?> ObtenerProductoAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {HabitacionColumns} FROM public.habitaciones WHERE id = @id;",
            connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? LeerHabitacion(reader) : null;
    }

    public async Task<Producto> CrearProductoAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO public.habitaciones
                (nombre, descripcion, precio_por_noche_centavos, capacidad, metros_cuadrados,
                 tipo_cama, categoria_id, caracteristicas, imagen_url, destacado)
            VALUES
                (@nombre, @descripcion, @precio_centavos, @capacidad, @metros_cuadrados,
                 @tipo_cama, @categoria_id, @caracteristicas, @imagen_url, @destacado)
            RETURNING id;
            """,
            connection);
        AddProductoParameters(command, producto);
        var id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        return producto with { Id = id };
    }

    public async Task<Producto?> ActualizarProductoAsync(
        int id,
        Producto producto,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            UPDATE public.habitaciones
            SET nombre = @nombre,
                descripcion = @descripcion,
                precio_por_noche_centavos = @precio_centavos,
                capacidad = @capacidad,
                metros_cuadrados = @metros_cuadrados,
                tipo_cama = @tipo_cama,
                categoria_id = @categoria_id,
                caracteristicas = @caracteristicas,
                imagen_url = @imagen_url,
                destacado = @destacado
            WHERE id = @id
            RETURNING id;
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        AddProductoParameters(command, producto);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null ? null : producto with { Id = id };
    }

    public async Task<(bool Eliminada, bool TieneReservas)> EliminarProductoAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var deleteCommand = new NpgsqlCommand(
            "DELETE FROM public.habitaciones WHERE id = @id AND reservas_activas = 0 RETURNING id;",
            connection);
        deleteCommand.Parameters.AddWithValue("id", id);
        if (await deleteCommand.ExecuteScalarAsync(cancellationToken) is not null)
        {
            return (true, false);
        }

        await using var checkCommand = new NpgsqlCommand(
            "SELECT reservas_activas FROM public.habitaciones WHERE id = @id;",
            connection);
        checkCommand.Parameters.AddWithValue("id", id);
        var count = await checkCommand.ExecuteScalarAsync(cancellationToken);
        return count is null ? (false, false) : (false, Convert.ToInt32(count, CultureInfo.InvariantCulture) > 0);
    }

    public async Task<ResultadoPaginado<Producto>> BuscarProductosAsync(
        string? q,
        int? categoriaId,
        int? huespedes,
        decimal? precioMin,
        decimal? precioMax,
        string? orden,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {HabitacionColumns} FROM public.habitaciones;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var productos = new List<Producto>();
        while (await reader.ReadAsync(cancellationToken))
        {
            productos.Add(LeerHabitacion(reader));
        }

        IEnumerable<Producto> consulta = productos;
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

    public async Task<IReadOnlyList<Reserva>> ObtenerReservasAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {ReservaColumns} FROM public.reservas ORDER BY creada_utc DESC;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var reservas = new List<Reserva>();
        while (await reader.ReadAsync(cancellationToken))
        {
            reservas.Add(LeerReserva(reader));
        }

        return reservas;
    }

    public async Task<IReadOnlyList<Reserva>> ObtenerReservasPropiasAsync(
        Guid authUserId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {ReservaColumns} FROM public.reservas " +
            "WHERE auth_user_id = @auth_user_id ORDER BY creada_utc DESC, id DESC;",
            connection);
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var reservas = new List<Reserva>();
        while (await reader.ReadAsync(cancellationToken))
        {
            reservas.Add(LeerReserva(reader));
        }

        return reservas;
    }

    public async Task<Reserva?> ObtenerReservaAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {ReservaColumns} FROM public.reservas WHERE id = @id;",
            connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? LeerReserva(reader) : null;
    }

    public async Task<Reserva?> ObtenerReservaPropiaAsync(
        int id,
        Guid authUserId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {ReservaColumns} FROM public.reservas WHERE id = @id AND auth_user_id = @auth_user_id;",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? LeerReserva(reader) : null;
    }

    public async Task<(Reserva? Reserva, string? Error)> CrearReservaAsync(
        ReservaRequest solicitud,
        Guid authUserId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var ids = solicitud.ProductosIds.Distinct().Order().ToArray();
        var habitaciones = await LeerHabitacionesParaTransaccionAsync(connection, transaction, ids, cancellationToken);
        var error = ValidarReserva(solicitud, habitaciones);
        if (error is not null)
        {
            return (null, error);
        }

        var id = await ObtenerSiguienteIdAsync(connection, transaction, "reservas", cancellationToken);
        var reserva = CrearReserva(id, solicitud, habitaciones.Values);
        foreach (var (productoId, (_, reservasActivas)) in habitaciones)
        {
            await ActualizarReservasActivasAsync(
                connection,
                transaction,
                productoId,
                reservasActivas + 1,
                cancellationToken);
        }

        await InsertarReservaAsync(connection, transaction, reserva, authUserId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (reserva, null);
    }

    public async Task<(Reserva? Reserva, string? Error)> ActualizarReservaAsync(
        int id,
        ReservaRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var referenciaReserva = await ObtenerReservaParaTransaccionAsync(connection, transaction, id, cancellationToken);
        if (referenciaReserva is null)
        {
            return (null, null);
        }

        var ids = referenciaReserva.ProductosIds
            .Concat(solicitud.ProductosIds)
            .Distinct()
            .Order()
            .ToArray();
        var habitaciones = await LeerHabitacionesParaTransaccionAsync(connection, transaction, ids, cancellationToken);
        var error = ValidarReserva(solicitud, habitaciones);
        if (error is not null)
        {
            return (null, error);
        }

        var mismosProductosYFechas =
            referenciaReserva.ProductosIds.Order().SequenceEqual(solicitud.ProductosIds.Order()) &&
            referenciaReserva.FechaEntrada == solicitud.FechaEntrada &&
            referenciaReserva.FechaSalida == solicitud.FechaSalida;
        var nuevaReserva = mismosProductosYFechas
            ? referenciaReserva with
            {
                NombreContacto = solicitud.NombreContacto.Trim(),
                Correo = solicitud.Correo.Trim(),
                Huespedes = solicitud.Huespedes
            }
            : CrearReserva(id, solicitud, habitaciones.Values) with
            {
                Codigo = referenciaReserva.Codigo,
                CreadaUtc = referenciaReserva.CreadaUtc
            };

        var idsAnteriores = referenciaReserva.ProductosIds.ToHashSet();
        var idsNuevos = solicitud.ProductosIds.ToHashSet();
        foreach (var (productoId, (_, reservasActivas)) in habitaciones)
        {
            var variacion = (idsNuevos.Contains(productoId) ? 1 : 0) -
                            (idsAnteriores.Contains(productoId) ? 1 : 0);
            if (variacion != 0)
            {
                await ActualizarReservasActivasAsync(
                    connection,
                    transaction,
                    productoId,
                    Math.Max(0, reservasActivas + variacion),
                    cancellationToken);
            }
        }

        await ActualizarReservaEnTransaccionAsync(connection, transaction, nuevaReserva, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (nuevaReserva, null);
    }

    public async Task<bool> EliminarReservaAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var reserva = await ObtenerReservaParaTransaccionAsync(connection, transaction, id, cancellationToken);
        if (reserva is null)
        {
            return false;
        }

        var habitaciones = await LeerHabitacionesParaTransaccionAsync(
            connection,
            transaction,
            reserva.ProductosIds.Order().ToArray(),
            cancellationToken);
        foreach (var (productoId, (_, reservasActivas)) in habitaciones)
        {
            await ActualizarReservasActivasAsync(
                connection,
                transaction,
                productoId,
                Math.Max(0, reservasActivas - 1),
                cancellationToken);
        }

        await using var command = new NpgsqlCommand(
            "DELETE FROM public.reservas WHERE id = @id;",
            connection,
            transaction);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static async Task<int> ObtenerSiguienteIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string tabla,
        CancellationToken cancellationToken)
    {
        var sequenceName = tabla switch
        {
            "reservas" => "reservas",
            _ => throw new ArgumentOutOfRangeException(nameof(tabla), tabla, "Tabla de secuencia no permitida.")
        };
        await using var command = new NpgsqlCommand(
            $"SELECT nextval(pg_get_serial_sequence('public.{sequenceName}', 'id'))::integer;",
            connection,
            transaction);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<Dictionary<int, (Producto Producto, int ReservasActivas)>> LeerHabitacionesParaTransaccionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        int[] ids,
        CancellationToken cancellationToken)
    {
        var resultado = new Dictionary<int, (Producto, int)>();
        if (ids.Length == 0)
        {
            return resultado;
        }

        await using var command = new NpgsqlCommand(
            """
            SELECT id, nombre, descripcion, precio_por_noche_centavos, capacidad, metros_cuadrados,
                   tipo_cama, categoria_id, caracteristicas, imagen_url, destacado, reservas_activas
            FROM public.habitaciones
            WHERE id = ANY(@ids)
            ORDER BY id
            FOR UPDATE;
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("ids", ids);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            resultado[reader.GetInt32(0)] = (LeerHabitacion(reader), reader.GetInt32(11));
        }

        return resultado;
    }

    private static async Task<Reserva?> ObtenerReservaParaTransaccionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        int id,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"SELECT {ReservaColumns} FROM public.reservas WHERE id = @id FOR UPDATE;",
            connection,
            transaction);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? LeerReserva(reader) : null;
    }

    private static async Task ActualizarReservasActivasAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        int productoId,
        int reservasActivas,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "UPDATE public.habitaciones SET reservas_activas = @reservas_activas WHERE id = @id;",
            connection,
            transaction);
        command.Parameters.AddWithValue("reservas_activas", reservasActivas);
        command.Parameters.AddWithValue("id", productoId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertarReservaAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Reserva reserva,
        Guid authUserId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO public.reservas
                (id, codigo, nombre_contacto, correo, productos_ids, fecha_entrada, fecha_salida,
                 huespedes, total_estimado_centavos, creada_utc, detalle_productos, auth_user_id)
            VALUES
                (@id, @codigo, @nombre_contacto, @correo, @productos_ids, @fecha_entrada, @fecha_salida,
                 @huespedes, @total_centavos, @creada_utc, CAST(@detalle_productos AS jsonb), @auth_user_id);
            """,
            connection,
            transaction);
        AddReservaParameters(command, reserva);
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ActualizarReservaEnTransaccionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Reserva reserva,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE public.reservas
            SET nombre_contacto = @nombre_contacto,
                correo = @correo,
                productos_ids = @productos_ids,
                fecha_entrada = @fecha_entrada,
                fecha_salida = @fecha_salida,
                huespedes = @huespedes,
                total_estimado_centavos = @total_centavos,
                detalle_productos = CAST(@detalle_productos AS jsonb)
            WHERE id = @id;
            """,
            connection,
            transaction);
        AddReservaParameters(command, reserva);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddReservaParameters(NpgsqlCommand command, Reserva reserva)
    {
        command.Parameters.AddWithValue("id", reserva.Id);
        command.Parameters.AddWithValue("codigo", reserva.Codigo);
        command.Parameters.AddWithValue("nombre_contacto", reserva.NombreContacto);
        command.Parameters.AddWithValue("correo", reserva.Correo);
        command.Parameters.AddWithValue("productos_ids", reserva.ProductosIds.ToArray());
        command.Parameters.AddWithValue("fecha_entrada", reserva.FechaEntrada);
        command.Parameters.AddWithValue("fecha_salida", reserva.FechaSalida);
        command.Parameters.AddWithValue("huespedes", reserva.Huespedes);
        command.Parameters.AddWithValue("total_centavos", ACentavos(reserva.TotalEstimado));
        command.Parameters.AddWithValue("creada_utc", reserva.CreadaUtc);
        command.Parameters.AddWithValue("detalle_productos", JsonSerializer.Serialize(reserva.DetalleProductos));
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

    private static Producto LeerHabitacion(NpgsqlDataReader reader) => new(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetString(2),
        DesdeCentavos(reader.GetInt64(3)),
        reader.GetInt32(4),
        reader.GetInt32(5),
        reader.GetString(6),
        reader.GetInt32(7),
        reader.GetFieldValue<string[]>(8),
        reader.GetString(9),
        reader.GetBoolean(10));

    private static Reserva LeerReserva(NpgsqlDataReader reader)
    {
        var detalles = JsonSerializer.Deserialize<DetalleReserva[]>(reader.GetString(10))
            ?? throw new InvalidDataException("El detalle de precios guardado en PostgreSQL no es válido.");

        return new Reserva(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetFieldValue<int[]>(4),
            reader.GetFieldValue<DateOnly>(5),
            reader.GetFieldValue<DateOnly>(6),
            reader.GetInt32(7),
            DesdeCentavos(reader.GetInt64(8)),
            reader.GetFieldValue<DateTimeOffset>(9),
            detalles);
    }

    private static void AddProductoParameters(NpgsqlCommand command, Producto producto)
    {
        command.Parameters.AddWithValue("nombre", producto.Nombre);
        command.Parameters.AddWithValue("descripcion", producto.Descripcion);
        command.Parameters.AddWithValue("precio_centavos", ACentavos(producto.PrecioPorNoche));
        command.Parameters.AddWithValue("capacidad", producto.Capacidad);
        command.Parameters.AddWithValue("metros_cuadrados", producto.MetrosCuadrados);
        command.Parameters.AddWithValue("tipo_cama", producto.TipoCama);
        command.Parameters.AddWithValue("categoria_id", producto.CategoriaId);
        command.Parameters.AddWithValue("caracteristicas", producto.Caracteristicas.ToArray());
        command.Parameters.AddWithValue("imagen_url", producto.ImagenUrl);
        command.Parameters.AddWithValue("destacado", producto.Destacado);
    }

    private static long ACentavos(decimal importe) =>
        decimal.ToInt64(decimal.Round(importe * 100m, 0, MidpointRounding.AwayFromZero));

    private static decimal DesdeCentavos(long centavos) => centavos / 100m;

    private static decimal RedondearMoneda(decimal importe) =>
        decimal.Round(importe, 2, MidpointRounding.AwayFromZero);
}
