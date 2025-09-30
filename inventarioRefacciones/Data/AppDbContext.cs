using Microsoft.EntityFrameworkCore;
using inventarioRefacciones.Models;

namespace inventarioRefacciones.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // =========== DbSets ===========
        public DbSet<InventarioItem> Inventario { get; set; } = null!;
        public DbSet<InventarioMovimiento> Movimientos { get; set; } = null!;
        public DbSet<Surtido> Surtidos { get; set; } = null!;
        public DbSet<SurtidoDet> SurtidosDet { get; set; } = null!;
        public DbSet<PoAlerta> PoAlertas { get; set; } = null!;
        public DbSet<PoAlertaDet> PoAlertasDet { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =========== InventarioItem ===========
            modelBuilder.Entity<InventarioItem>(e =>
            {
                // Si tu clase tiene [Table("TU_TABLA_INVENTARIO")] no es necesario ToTable aquí.
                e.Property(x => x.RowVersion).IsRowVersion();

               

                // Precios siguen como decimal
                e.Property(x => x.PrecioU).HasPrecision(18, 4);
                e.Property(x => x.PrecioConversion).HasPrecision(18, 6);

                // Índices útiles
                e.HasIndex(x => x.Po);
                e.HasIndex(x => x.StatusReview);
                e.HasIndex(x => x.StatusMg);
                e.HasIndex(x => x.StatusSp);
                e.HasIndex(x => x.FlgStock);
            });

            // =========== InventarioMovimiento (Kardex) ===========
            modelBuilder.Entity<InventarioMovimiento>(e =>
            {
                e.ToTable("INV_MOVIMIENTOS");
                e.HasKey(x => x.IdMov);
                e.HasIndex(x => x.ItemId);

               

                e.HasOne(x => x.Item)
                 .WithMany()                       // si agregas ICollection<InventarioMovimiento> en Item, cambia a .WithMany(i => i.Movimientos)
                 .HasForeignKey(x => x.ItemId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // =========== Surtido (header) ===========
            modelBuilder.Entity<Surtido>(e =>
            {
                e.ToTable("INV_SURTIDO");
                e.HasKey(x => x.IdSurtido);
                e.HasMany(s => s.Detalles)
                 .WithOne(d => d.Surtido!)
                 .HasForeignKey(d => d.SurtidoId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(x => x.Status);
                e.HasIndex(x => x.Usuario);
            });

            // =========== SurtidoDet (detalle) ===========
            modelBuilder.Entity<SurtidoDet>(e =>
            {
                e.ToTable("INV_SURTIDO_DET");
                e.HasKey(x => x.IdDet);

                // Cantidad ENTERO -> NO precision
                e.HasOne(d => d.Item)
                 .WithMany()
                 .HasForeignKey(d => d.ItemId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(x => new { x.SurtidoId, x.ItemId }).IsUnique(false);
            });

            // =========== Alertas por PO ===========
            modelBuilder.Entity<PoAlerta>(e =>
            {
                e.ToTable("INV_PO_ALERTA");
                e.HasKey(x => x.IdAlerta);
                e.HasIndex(x => new { x.Po, x.Tipo, x.Estado });

                e.HasMany(x => x.Detalles)
                 .WithOne(d => d.Alerta!)
                 .HasForeignKey(d => d.AlertaId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PoAlertaDet>(e =>
            {
                e.ToTable("INV_PO_ALERTA_DET");
                e.HasKey(x => x.IdDet);
                e.HasIndex(x => new { x.AlertaId, x.ParteNo });

                
            });
        }
    }
}
