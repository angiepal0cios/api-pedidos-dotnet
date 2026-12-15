using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api;

public sealed class PedidosDb(DbContextOptions<PedidosDb> options) : DbContext(options)
{
    public DbSet<Pedido> Pedidos => Set<Pedido>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var pedido = modelBuilder.Entity<Pedido>();

        // La garantía real contra duplicados. Aunque dos peticiones lleguen a la vez, o haya
        // varias copias de la API corriendo, la base de datos solo acepta una.
        pedido.HasIndex(p => p.ClaveIdempotencia).IsUnique();

        pedido.Property(p => p.ClaveIdempotencia).HasMaxLength(64);
        pedido.Property(p => p.Huella).HasMaxLength(64);
        pedido.Property(p => p.Cliente).HasMaxLength(100);
        pedido.Property(p => p.Producto).HasMaxLength(100);
        pedido.Property(p => p.PrecioUnitario).HasPrecision(18, 2);
        pedido.Property(p => p.Total).HasPrecision(18, 2);

        // La base no guarda la zona horaria: al leer se vuelve a marcar como UTC.
        pedido.Property(p => p.CreadoUtc)
            .HasConversion(fecha => fecha, fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));
    }
}
