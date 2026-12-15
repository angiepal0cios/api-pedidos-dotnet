using System.ComponentModel.DataAnnotations;

namespace Pedidos.Api;

public sealed record CrearPedido(
    [Required, StringLength(100, MinimumLength = 2)] string Cliente,
    [Required, StringLength(100, MinimumLength = 2)] string Producto,
    [Range(1, 1000)] int Cantidad,
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    decimal PrecioUnitario);

public sealed record PedidoRespuesta(
    Guid Id, string Cliente, string Producto, int Cantidad, decimal PrecioUnitario, decimal Total, DateTime CreadoUtc)
{
    public static PedidoRespuesta Desde(Pedido p) =>
        new(p.Id, p.Cliente, p.Producto, p.Cantidad, p.PrecioUnitario, p.Total, p.CreadoUtc);
}
