using System.Security.Cryptography;
using System.Text;

namespace Pedidos.Api;

/// <summary>
/// Exige la cabecera X-Api-Key en todo /api. Es un middleware para que se revise antes que
/// los datos enviados. La clave nunca está en el código: viene de la configuración.
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate siguiente, IConfiguration configuracion)
{
    private readonly byte[] _esperada = Huella(configuracion["ApiKey"]!);

    public Task InvokeAsync(HttpContext contexto)
    {
        if (!contexto.Request.Path.StartsWithSegments("/api"))
            return siguiente(contexto);

        // Comparación en tiempo constante: no revela cuántos caracteres acertaron.
        var recibida = Huella(contexto.Request.Headers["X-Api-Key"].ToString());
        return CryptographicOperations.FixedTimeEquals(recibida, _esperada)
            ? siguiente(contexto)
            : Results.Problem(statusCode: 401, title: "Falta la cabecera X-Api-Key o no es válida").ExecuteAsync(contexto);
    }

    private static byte[] Huella(string texto) => SHA256.HashData(Encoding.UTF8.GetBytes(texto));
}
