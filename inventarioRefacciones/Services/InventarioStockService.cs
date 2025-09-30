using inventarioRefacciones.Data;
using inventarioRefacciones.Models;
using Microsoft.EntityFrameworkCore;

namespace inventarioRefacciones.Services
{
    public class InventarioStockService : IInventarioStockService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<InventarioStockService> _logger;

        public InventarioStockService(AppDbContext db, ILogger<InventarioStockService> logger)
        {
            _db = db; _logger = logger;
        }

        public async Task AgregarExistenciasAsync(int itemId, int cantidad, string? referencia, string? comentarios, string usuario)
        {
            if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor a 0.", nameof(cantidad));

            await using var tx = await _db.Database.BeginTransactionAsync();

            var item = await _db.Inventario
                .Where(x => x.IdNo == itemId)
                .FirstOrDefaultAsync();

            if (item == null) throw new InvalidOperationException("Item no encontrado.");
            if (item.FlgStock != true || item.StatusSp != "APPROVED" || item.StatusMg != "APPROVED" || item.Estatus != "ACTIVO")
                throw new InvalidOperationException("El item no está publicado para agregar existencias.");

            var antes = item.Existencia ?? 0;
            var despues = antes + cantidad;

            item.Existencia = despues;
            item.LastUpdate = DateTime.UtcNow;

            _db.Movimientos.Add(new InventarioMovimiento
            {
                ItemId = item.IdNo,
                Tipo = "IN",
                Cantidad = cantidad,
                ExiAntes = antes,
                ExiDespues = despues,
                Referencia = referencia,
                Comentarios = comentarios,
                Usuario = usuario,
                Fecha = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }
}
