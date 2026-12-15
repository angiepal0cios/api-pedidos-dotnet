namespace Pedidos.Api;

public sealed class Pedido
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Identifica el intento de compra. La base de datos no permite dos pedidos con la misma clave.</summary>
    public required string ClaveIdempotencia { get; init; }

    /// <summary>Huella del contenido, para detectar si reutilizan la clave con un pedido distinto.</summary>
    public required string Huella { get; init; }

    public required string Cliente { get; init; }
    public required string Producto { get; init; }
    public required int Cantidad { get; init; }
    public required decimal PrecioUnitario { get; init; }
    public decimal Total { get; init; }
    public DateTime CreadoUtc { get; init; } = DateTime.UtcNow;
}
