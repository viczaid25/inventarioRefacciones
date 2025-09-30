using inventarioRefacciones.Data;
using inventarioRefacciones.Models;
using inventarioRefacciones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventarioRefacciones.Controllers
{
    public class SurtidoController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ISurtidoService _svc;
        private readonly ILogger<SurtidoController> _logger;

        public SurtidoController(AppDbContext db, ISurtidoService svc, ILogger<SurtidoController> logger)
        {
            _db = db; _svc = svc; _logger = logger;
        }

        // Crear carrito y redirigir a editar
        [HttpGet]
        public async Task<IActionResult> Nuevo()
        {
            var user = User?.Identity?.Name ?? "usuario@intra";
            var s = await _svc.CrearAsync(user);
            return RedirectToAction(nameof(Editar), new { id = s.IdSurtido });
        }

        // Ver carrito + buscador
        [HttpGet]
        public async Task<IActionResult> Editar(int id, string? q)
        {
            var s = await _svc.ObtenerAsync(id);
            if (s == null) return NotFound();

            // Buscar items publicados
            var query = _db.Inventario.Where(x =>
                x.FlgStock == true && x.StatusMg == "APPROVED" && x.StatusSp == "APPROVED" && x.Estatus == "ACTIVO");

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x =>
                    (x.ParteNo ?? "").Contains(q) || (x.Descripcion ?? "").Contains(q) || (x.Po ?? "").Contains(q));

            ViewBag.Q = q;
            ViewBag.Items = await query.OrderBy(x => x.ParteNo).Take(50).ToListAsync();
            return View(s);
        }

        // Agregar línea al carrito
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarLinea(int id, int itemId, int cantidad, string? comentarios)
        {
            try
            {
                await _svc.AgregarLineaAsync(id, itemId, cantidad, comentarios);
                return RedirectToAction(nameof(Editar), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error AgregarLinea");
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Editar), new { id });
            }
        }

        // Actualizar cantidad
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarLinea(int id, int detId, int cantidad)
        {
            try
            {
                await _svc.ActualizarLineaAsync(detId, cantidad);
                return RedirectToAction(nameof(Editar), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ActualizarLinea");
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Editar), new { id });
            }
        }

        // Eliminar línea
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarLinea(int id, int detId)
        {
            try
            {
                await _svc.EliminarLineaAsync(detId);
                return RedirectToAction(nameof(Editar), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error EliminarLinea");
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Editar), new { id });
            }
        }

        // Finalizar (descontar inventario)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finalizar(int id, string? comentarios)
        {
            try
            {
                var user = User?.Identity?.Name ?? "usuario@intra";
                var s = await _svc.ObtenerAsync(id) ?? throw new InvalidOperationException("Surtido no encontrado.");
                s.Comentarios = comentarios;

                await _svc.FinalizarAsync(id, user);

                TempData["ok"] = $"Surtido {s.Folio ?? $"SURT-{id:D6}"} completado.";
                return RedirectToAction("Index", "Inventario");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error Finalizar surtido {id}", id);
                TempData["error"] = ex.Message;
                return RedirectToAction(nameof(Editar), new { id });
            }
        }
    }
}
