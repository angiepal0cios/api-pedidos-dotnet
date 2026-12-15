using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Api;

namespace Pedidos.Tests;

/// <summary>
/// Levanta la API completa con una base de datos nueva para cada prueba.
/// Usa SQLite, o SQL Server si existe la variable PRUEBAS_SQLSERVER (así corre en GitHub Actions).
/// </summary>
public sealed class ApiDePrueba : WebApplicationFactory<Program>
{
    public const string ApiKey = "clave-solo-para-pruebas";

    private readonly string _nombre = $"pedidos_{Guid.NewGuid():N}";
    private readonly string? _sqlServer = Environment.GetEnvironmentVariable("PRUEBAS_SQLSERVER");

    private string ArchivoSqlite => Path.Combine(Path.GetTempPath(), _nombre + ".db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ApiKey", ApiKey);
        builder.UseSetting("Logging:LogLevel:Default", "None");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "None");
        if (string.IsNullOrEmpty(_sqlServer))
        {
            builder.UseSetting("Db:Proveedor", "Sqlite");
            builder.UseSetting("ConnectionStrings:Pedidos", $"Data Source={ArchivoSqlite};Pooling=False");
        }
        else
        {
            builder.UseSetting("Db:Proveedor", "SqlServer");
            builder.UseSetting("ConnectionStrings:Pedidos",
                new SqlConnectionStringBuilder(_sqlServer) { InitialCatalog = _nombre }.ConnectionString);
        }
    }

    public HttpClient CrearCliente(string? apiKey = ApiKey)
    {
        var cliente = CreateClient();
        if (apiKey is not null) cliente.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        return cliente;
    }

    public async Task<int> ContarPedidosAsync()
    {
        await using var alcance = Services.CreateAsyncScope();
        return await alcance.ServiceProvider.GetRequiredService<PedidosDb>().Pedidos.CountAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await using (var alcance = Services.CreateAsyncScope())
            await alcance.ServiceProvider.GetRequiredService<PedidosDb>().Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }
}
