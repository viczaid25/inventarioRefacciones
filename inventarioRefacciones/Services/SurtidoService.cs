using inventarioRefacciones.Data;
using inventarioRefacciones.Models;
using Microsoft.EntityFrameworkCore;

namespace inventarioRefacciones.Services
{
    public class SurtidoService : ISurtidoService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<SurtidoService> _logger;

        public SurtidoService(AppDbContext db, ILogger<SurtidoService> logger)
        {
            _db = db; _logger = logger;
        }

        public async Task<Surtido> CrearAsync(string usuario, string? comentarios = null)
        {
            var s = new Surtido
            {
                Usuario = usuario,
                Comentarios = comentarios,
                Status = "OPEN",
                Fecha = DateTime.UtcNow,
                Folio = null // si quieres, genera después al cerrar
            };
            _db.Surtidos.Add(s);
            await _db.SaveChangesAsync();
            return s;
        }

        public Task<Surtido?> ObtenerAsync(int id) =>
            _db.Surtidos
               .Include(x => x.Detalles)
               .ThenInclude(d => d.Item!)
               .FirstOrDefaultAsync(x => x.IdSurtido == id);

        public async Task AgregarLineaAsync(int surtidoId, int itemId, int cantidad, string? comentarios = null)
        {
            if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor a 0.", nameof(cantidad));

            var s = await ObtenerAsync(surtidoId) ?? throw new InvalidOperationException("Surtido no encontrado.");
            if (s.Status != "OPEN") throw new InvalidOperationException("El surtido no está abierto.");

            var item = await _db.Inventario.FirstOrDefaultAsync(i =>
                i.IdNo == itemId &&
                i.FlgStock == true && i.StatusMg == "APPROVED" && i.StatusSp == "APPROVED" && i.Estatus == "ACTIVO");
            if (item == null) throw new InvalidOperationException("Item no elegible para surtir.");

            // Si ya existe línea del mismo item, suma
            var det = s.Detalles.FirstOrDefault(d => d.ItemId == itemId);
            if (det != null)
            {
                det.Cantidad += cantidad;
                if (!string.IsNullOrWhiteSpace(comentarios))
                    det.Comentarios = (det.Comentarios + " " + comentarios).Trim();
            }
            else
            {
                s.Detalles.Add(new SurtidoDet
                {
                    ItemId = itemId,
                    Cantidad = cantidad,
                    Comentarios = comentarios
                });
            }

            await _db.SaveChangesAsync();
        }

        public async Task ActualizarLineaAsync(int detId, int nuevaCantidad)
        {
            if (nuevaCantidad < 0) throw new ArgumentException("Cantidad inválida.");
            var det = await _db.SurtidosDet.Include(d => d.Surtido).FirstOrDefaultAsync(d => d.IdDet == detId)
                      ?? throw new InvalidOperationException("Línea no encontrada.");
            if (det.Surtido!.Status != "OPEN") throw new InvalidOperationException("El surtido no está abierto.");

            if (nuevaCantidad == 0)
                _db.SurtidosDet.Remove(det);
            else
                det.Cantidad = nuevaCantidad;

            await _db.SaveChangesAsync();
        }

        public async Task EliminarLineaAsync(int detId)
        {
            var det = await _db.SurtidosDet.Include(d => d.Surtido).FirstOrDefaultAsync(d => d.IdDet == detId)
                      ?? throw new InvalidOperationException("Línea no encontrada.");
            if (det.Surtido!.Status != "OPEN") throw new InvalidOperationException("El surtido no está abierto.");
            _db.SurtidosDet.Remove(det);
            await _db.SaveChangesAsync();
        }

        public async Task FinalizarAsync(int surtidoId, string usuario)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var s = await _db.Surtidos
                .Include(x => x.Detalles)
                .ThenInclude(d => d.Item!)
                .FirstOrDefaultAsync(x => x.IdSurtido == surtidoId)
                ?? throw new InvalidOperationException("Surtido no encontrado.");

            if (s.Status != "OPEN") throw new InvalidOperationException("El surtido no está abierto.");
            if (!s.Detalles.Any()) throw new InvalidOperationException("El carrito está vacío.");

            // Valida y descuenta
            foreach (var d in s.Detalles)
            {
                var item = await _db.Inventario.FirstOrDefaultAsync(i => i.IdNo == d.ItemId)
                           ?? throw new InvalidOperationException($"Item {d.ItemId} no existe.");

                if (item.FlgStock != true || item.StatusMg != "APPROVED" || item.StatusSp != "APPROVED" || item.Estatus != "ACTIVO")
                    throw new InvalidOperationException($"Item {item.ParteNo} no está publicado.");

                var antes = item.Existencia ?? 0;
                if (d.Cantidad <= 0) throw new InvalidOperationException("Cantidad inválida en una línea.");
                if (antes < d.Cantidad)
                    throw new InvalidOperationException($"Stock insuficiente para {item.ParteNo}. Disponible: {antes:N2}.");

                var despues = antes - d.Cantidad;
                item.Existencia = despues;
                item.LastUpdate = DateTime.UtcNow;

                _db.Movimientos.Add(new InventarioMovimiento
                {
                    ItemId = item.IdNo,
                    Tipo = "OUT",
                    Cantidad = d.Cantidad,
                    ExiAntes = antes,
                    ExiDespues = despues,
                    Referencia = $"SURT-{s.IdSurtido}",
                    Comentarios = d.Comentarios,
                    Usuario = usuario,
                    Fecha = DateTime.UtcNow
                });
            }

            s.Status = "COMPLETED";
            s.Usuario = usuario;
            s.Fecha = DateTime.UtcNow;
            s.Folio = $"SURT-{s.IdSurtido:D6}";

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }
}
