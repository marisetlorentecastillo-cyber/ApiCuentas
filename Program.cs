using Serilog.Context;
using FluentValidation;
using ApiCuentas.Application.Validators;
using ApiCuentas.Application.DTOs;
using Microsoft.EntityFrameworkCore;
using Serilog;
using ApiCuentas.Application;
using ApiCuentas.Domain;
using ApiCuentas.Infrastructure;

// Crea el objeto que permite configurar la aplicación.
var builder = WebApplication.CreateBuilder(args);

// Registra Entity Framework Core con PostgreSQL.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PostgreSQL")));

// Aquí continúa la configuración de Serilog...
// Configura Serilog como el sistema de registros de la aplicación.
// Lee la configuración, incorpora propiedades de contexto
// y muestra los registros estructurados en la consola.
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();

    // Lee la dirección de Seq desde la configuración.
    var seqServerUrl = context.Configuration["Seq:ServerUrl"];

    // Envía los registros a Seq solamente cuando exista una dirección configurada.
    if (!string.IsNullOrWhiteSpace(seqServerUrl))
    {
        configuration.WriteTo.Seq(seqServerUrl);
    }
});

// Construye la aplicación con la configuración anterior.
// Activa la generación automática de OpenAPI.
builder.Services.AddOpenApi();

// Permite devolver errores controlados con el formato ProblemDetails.
builder.Services.AddProblemDetails();

// Registra el servicio de cuentas para usarlo mediante inyección de dependencias.
builder.Services.AddScoped<ICuentaService, CuentaService>();
builder.Services.AddScoped<IValidator<CrearCuentaDto>, CrearCuentaDtoValidator>();
var app = builder.Build();
// Registra automáticamente información de cada solicitud HTTP:
// método, ruta, código de respuesta y tiempo de ejecución.
app.Use(async (context, next) =>
{
    var requestId = context.TraceIdentifier;

    using (LogContext.PushProperty("requestId", requestId))
    {
        await next();
    }
});
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

// Publica el documento OpenAPI cuando estamos desarrollando.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "API Cuentas v1");
        options.RoutePrefix = "swagger";
    });
}

// GET /api/v1/cuentas
// Obtiene todas las cuentas y registra la cantidad encontrada.
app.MapGet(
    "/api/v1/cuentas",
    (ICuentaService servicio, ILogger<Program> logger) =>
    {
        logger.LogDebug(
    "Iniciando consulta de todas las cuentas");
        var cuentas = servicio.ObtenerTodas();

        logger.LogInformation(
            "Consultando todas las cuentas. Cantidad: {Cantidad}",
            cuentas.Count);

        var respuesta = cuentas
    .Select(cuenta => new CuentaDto
    {
        Id = cuenta.Id,
        Nombre = cuenta.Nombre,
        Saldo = cuenta.Saldo,
        Activa = cuenta.Activa
    })
    .ToList();

return Results.Ok(respuesta);
    })
    .WithName("ObtenerCuentas")
    .WithSummary("Obtiene la lista completa de cuentas")
    .WithDescription("Devuelve todas las cuentas registradas.")
    .Produces<IReadOnlyList<Cuenta>>(StatusCodes.Status200OK);
    
// GET /cuentas/{id}
// Busca una cuenta utilizando su identificador.
app.MapGet(
    "/api/v1/cuentas/{id:int}",
    (int id, ICuentaService servicio, ILogger<Program> logger) =>
    {
    var cuenta = servicio.ObtenerPorId(id);

    if (cuenta is null)
    {
        // Registra una advertencia indicando qué cuenta no fue encontrada.
    logger.LogWarning(
        "No se encontró la cuenta con Id {CuentaId}",
        id);

    return Results.NotFound();
    }

    var respuesta = new CuentaDto
{
    Id = cuenta.Id,
    Nombre = cuenta.Nombre,
    Saldo = cuenta.Saldo,
    Activa = cuenta.Activa
};

return Results.Ok(respuesta);
})

.WithName("ObtenerCuentaPorId")
.WithSummary("Obtiene una cuenta por su identificador")
.WithDescription("Devuelve la cuenta solicitada o 404 cuando no existe.")
.Produces<CuentaDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// POST /cuentas
// Crea una cuenta con los datos enviados por el cliente.
app.MapPost(
    "/api/v1/cuentas",
    async (
    CrearCuentaDto solicitud,
    ICuentaService servicio,
    IValidator<CrearCuentaDto> validator
) =>
{   
    var resultadoValidacion = await validator.ValidateAsync(solicitud);

if (!resultadoValidacion.IsValid)
{
    var errores = resultadoValidacion.Errors
        .GroupBy(error => error.PropertyName)
        .ToDictionary(
            grupo => grupo.Key,
            grupo => grupo.Select(error => error.ErrorMessage).ToArray()
        );

    return Results.ValidationProblem(errores);
}

    var nuevaCuenta = servicio.Crear(
        solicitud.Nombre,
        solicitud.Saldo,
        solicitud.Activa
    );

    var respuesta = new CuentaDto
{
    Id = nuevaCuenta.Id,
    Nombre = nuevaCuenta.Nombre,
    Saldo = nuevaCuenta.Saldo,
    Activa = nuevaCuenta.Activa
};

return Results.Created(
    $"/api/v1/cuentas/{nuevaCuenta.Id}",
    respuesta
);
})

.WithName("CrearCuenta")
.WithSummary("Crea una cuenta nueva")
.WithDescription("Recibe los datos de una cuenta y devuelve la cuenta creada.")
.Accepts<CrearCuentaDto>("application/json")
.Produces<CuentaDto>(StatusCodes.Status201Created)
.ProducesValidationProblem(StatusCodes.Status400BadRequest);


// PUT /cuentas/{id}
// Actualiza completamente una cuenta existente.
app.MapPut(
    "/api/v1/cuentas/{id:int}",
    async (
    int id,
    CrearCuentaDto solicitud,
    ICuentaService servicio,
    IValidator<CrearCuentaDto> validator
) =>
{   
    var resultadoValidacion = await validator.ValidateAsync(solicitud);

if (!resultadoValidacion.IsValid)
{
    var errores = resultadoValidacion.Errors
        .GroupBy(error => error.PropertyName)
        .ToDictionary(
            grupo => grupo.Key,
            grupo => grupo.Select(error => error.ErrorMessage).ToArray()
        );

    return Results.ValidationProblem(errores);
}

    var cuentaActualizada = servicio.Actualizar(
        id,
        solicitud.Nombre,
        solicitud.Saldo,
        solicitud.Activa
    );

    if (cuentaActualizada is null)
    {
        return Results.NotFound();
    }

    var respuesta = new CuentaDto
{
    Id = cuentaActualizada.Id,
    Nombre = cuentaActualizada.Nombre,
    Saldo = cuentaActualizada.Saldo,
    Activa = cuentaActualizada.Activa
};

return Results.Ok(respuesta);
})
.WithName("ActualizarCuenta")
.WithSummary("Actualiza una cuenta existente")
.WithDescription("Actualiza todos los datos de una cuenta o devuelve 404 si no existe.")
.Accepts<CrearCuentaDto>("application/json")
.Produces<CuentaDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.ProducesValidationProblem(StatusCodes.Status400BadRequest);

// DELETE /cuentas/{id}
// Elimina una cuenta utilizando su identificador.
app.MapDelete(
    "/api/v1/cuentas/{id:int}",
    (int id, ICuentaService servicio) =>
{
    var eliminada = servicio.Eliminar(id);

    if (!eliminada)
    {
        return Results.NotFound();
    }

    return Results.NoContent();
})

.WithName("EliminarCuenta")
.WithSummary("Elimina una cuenta")
.WithDescription("Elimina la cuenta indicada o devuelve 404 si no existe.")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

// Endpoint utilizado únicamente para comprobar el manejo controlado de errores.
app.MapGet(
    "/api/v1/prueba-error",
    (ILogger<Program> logger) =>
{
    // Registra un error estructurado antes de generar la excepción de prueba.
    logger.LogError(
        "Se ejecutó una prueba de error controlado en la ruta {Ruta}",
        "/api/v1/prueba-error");

    throw new InvalidOperationException(
        "Este detalle interno no debe llegar al cliente.");
});

// Inicia la aplicación y queda esperando peticiones HTTP.
app.Run();

// Define los datos que se reciben para crear una cuenta.
// No incluye Id porque la API lo genera automáticamente.
record CrearCuentaRequest(
    // Nombre de la nueva cuenta.
    string Nombre,

    // Saldo inicial.
    decimal Saldo,

    // Estado inicial.
    bool Activa
);