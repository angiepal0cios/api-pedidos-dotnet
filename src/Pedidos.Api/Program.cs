using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pedidos.Api;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(builder.Configuration["ApiKey"]))
    throw new InvalidOperationException("Falta ApiKey. Defínela con la variable de entorno ApiKey (revisa el README).");

var proveedor = builder.Configuration["Db:Proveedor"] ?? "Sqlite";
var conexion = builder.Configuration.GetConnectionString("Pedidos") ?? "Data Source=pedidos.db";
builder.Services.AddDbContext<PedidosDb>(opciones => _ = proveedor switch
{
    "SqlServer" => opciones.UseSqlServer(conexion),
    "Sqlite" => opciones.UseSqlite(conexion),
    _ => throw new InvalidOperationException($"Db:Proveedor debe ser SqlServer o Sqlite (llegó {proveedor})"),
});

builder.Services.AddScoped<ServicioPedidos>();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 16 * 1024);
builder.Services.AddRateLimiter(limites =>
{
    limites.RejectionStatusCode = 429;
    limites.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseMiddleware<ApiKeyMiddleware>();

await using (var alcance = app.Services.CreateAsyncScope())
    await alcance.ServiceProvider.GetRequiredService<PedidosDb>().Database.EnsureCreatedAsync();

app.MapGet("/salud", () => Results.Ok(new { estado = "ok" }));

var pedidos = app.MapGroup("/api/pedidos");

pedidos.MapPost("/", async (
    CrearPedido datos,
    [FromHeader(Name = "Idempotency-Key")] string? clave,
    ServicioPedidos servicio,
    CancellationToken cancelacion) =>
{
    if (string.IsNullOrWhiteSpace(clave) || clave.Length > 64)
        return Results.Problem(statusCode: 400, title: "Envía la cabecera Idempotency-Key (máximo 64 caracteres)");

    if (decimal.Round(datos.PrecioUnitario, 2) != datos.PrecioUnitario)
        return Results.Problem(statusCode: 400, title: "El precio admite como máximo 2 decimales");

    var (resultado, pedido) = await servicio.CrearAsync(clave, datos, cancelacion);
    var respuesta = PedidoRespuesta.Desde(pedido);
    return resultado switch
    {
        Resultado.Creado => Results.Created($"/api/pedidos/{pedido.Id}", respuesta),
        Resultado.Repetido => Results.Ok(respuesta),
        _ => Results.Problem(statusCode: 422, title: "Esa Idempotency-Key ya se usó con un pedido distinto"),
    };
});

pedidos.MapGet("/{id:guid}", async (Guid id, ServicioPedidos servicio, CancellationToken cancelacion) =>
    await servicio.ObtenerAsync(id, cancelacion) is { } pedido
        ? Results.Ok(PedidoRespuesta.Desde(pedido))
        : Results.NotFound());

app.Run();

public partial class Program;
