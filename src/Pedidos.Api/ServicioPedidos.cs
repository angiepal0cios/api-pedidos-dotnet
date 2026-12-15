using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api;

public enum Resultado { Creado, Repetido, ClaveReutilizada }

public sealed class ServicioPedidos(PedidosDb db)
{
    public async Task<(Resultado Resultado, Pedido Pedido)> CrearAsync(
        string clave, CrearPedido datos, CancellationToken cancelacion)
    {
        var huella = CalcularHuella(datos);

        // Camino rápido: el reintento llega cuando el primer pedido ya está guardado.
        if (await BuscarPorClaveAsync(clave, cancelacion) is { } existente)
            return Comparar(existente, huella);

        var pedido = new Pedido
        {
            ClaveIdempotencia = clave,
            Huella = huella,
            Cliente = datos.Cliente,
            Producto = datos.Producto,
            Cantidad = datos.Cantidad,
            PrecioUnitario = datos.PrecioUnitario,
            Total = datos.Cantidad * datos.PrecioUnitario,
        };
        db.Pedidos.Add(pedido);

        try
        {
            await db.SaveChangesAsync(cancelacion);
            return (Resultado.Creado, pedido);
        }
        catch (DbUpdateException)
        {
            // Dos clics casi simultáneos: ninguno encontró el pedido, los dos intentaron guardar
            // y el índice único rechazó a este. Se devuelve el que sí entró.
            db.ChangeTracker.Clear();
            if (await BuscarPorClaveAsync(clave, cancelacion) is { } ganador)
                return Comparar(ganador, huella);

            // No era un duplicado sino otro problema (por ejemplo, se cayó la base): no se oculta.
            throw;
        }
    }

    public Task<Pedido?> ObtenerAsync(Guid id, CancellationToken cancelacion) =>
        db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancelacion);

    private Task<Pedido?> BuscarPorClaveAsync(string clave, CancellationToken cancelacion) =>
        db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.ClaveIdempotencia == clave, cancelacion);

    private static (Resultado, Pedido) Comparar(Pedido existente, string huella) =>
        (existente.Huella == huella ? Resultado.Repetido : Resultado.ClaveReutilizada, existente);

    private static string CalcularHuella(CrearPedido datos)
    {
        // Se normaliza el precio para que 10 y 10.00 cuenten como el mismo pedido.
        var normalizado = datos with { PrecioUnitario = decimal.Round(datos.PrecioUnitario, 2) + 0.00m };
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(normalizado)));
    }
}
