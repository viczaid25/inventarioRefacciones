using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using inventarioRefacciones.Data;
using inventarioRefacciones.Models;
using inventarioRefacciones.Models.ViewModels;
using inventarioRefacciones.Services;

namespace inventarioRefacciones.Controllers
{
    public class InventarioController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IPoOracleService _poSvc;
        private readonly IInventarioStockService _stockSvc;
        private readonly ILogger<InventarioController> _logger;

        private static string NormDesc(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            s = s.Trim().ToUpperInvariant();
            s = RemoveDiacritics(s);
            // colapsa espacios múltiples
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ");
            return s;
        }

        private static string RemoveDiacritics(string text)
        {
            var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(capacity: normalized.Length);
            foreach (var ch in normalized)
            {
                var uc = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }



        public InventarioController(
            AppDbContext db,
            IPoOracleService poSvc,
            IInventarioStockService stockSvc,
            ILogger<InventarioController> logger)
        {

            _db = db;
            _poSvc = poSvc;
            _stockSvc = stockSvc;
            _logger = logger;
        }

        // GET: formulario para capturar PO
        [HttpGet]
        public IActionResult CrearDesdePO()
        {
            return View(new CreateDesdePoVm());
        }

        // POST: consulta Oracle y muestra líneas editables
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearDesdePO(CreateDesdePoVm vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            try
            {
                var lineas = await _poSvc.ObtenerLineasPorPoAsync(vm.NumeroPo);

                // Prellenar campos que se repetirán al guardar
                foreach (var l in lineas)
                {
                    l.Descripcion = l.Item_Description;
                    l.Existencia = l.Cantidad_Recibida; 
                    l.EstatusInventario = "PENDIENTE";
                }

                vm.Lineas = lineas;
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consultando Oracle para PO {po}", vm.NumeroPo);
                ModelState.AddModelError("", "No se pudo consultar Oracle. Revisa la conexión o el número de PO.");
                return View(vm);
            }
        }

        // POST: guarda las filas seleccionadas en SQL Server
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarDesdePO(CreateDesdePoVm vm, string? action)
        {

            _logger.LogInformation("POST GuardarDesdePO: NumeroPo={NumeroPo}, Lineas={Count}",
                vm?.NumeroPo, vm?.Lineas?.Count ?? 0);

            if (vm.Lineas == null || vm.Lineas.Count == 0)
            {
                ModelState.AddModelError("", "No hay líneas para guardar.");
                return View("CrearDesdePO", vm);
            }

            // Validación simple
            var aGuardar = vm.Lineas
                .Where(x => x.Seleccionado && x.Existencia.HasValue && x.Existencia.Value > 0)
                .ToList();

            if (aGuardar.Count == 0)
            {
                ModelState.AddModelError("", "Selecciona al menos una línea con existencia > 0.");
                return View("CrearDesdePO", vm);
            }

            // Validación simple igual que antes...
            var seleccion = vm.Lineas.Where(x => x.Seleccionado).ToList();

            // claves de descripción de la selección
            var descSelKeys = seleccion
                .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                .Select(l => NormDesc(l.Item_Description))
                .Distinct()
                .ToList();

            // descripciones existentes en inventario (publicados o no; evita duplicar de raíz)
            var descInvKeys = await _db.Inventario
                .Where(i => i.Descripcion != null)
                .Select(i => NormDesc(i.Descripcion))
                .ToListAsync();

            // Partición
            var paraCrear = seleccion
                .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                .Where(l => !descInvKeys.Contains(NormDesc(l.Item_Description)))
                .Where(l => l.Existencia.HasValue && l.Existencia.Value > 0)
                .ToList();

            var yaExisten = seleccion
                .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                .Where(l => descInvKeys.Contains(NormDesc(l.Item_Description)))
                .ToList();

            var sinDesc = seleccion
                .Where(l => string.IsNullOrWhiteSpace(l.Item_Description))
                .ToList();

            // ======= CREA SOLO NUEVOS =======
            foreach (var l in paraCrear)
            {
                var item = new InventarioItem
                {
                    Descripcion = l.Item_Description,
                    ParteNo = null,                 // no lo tenemos
                    Linea = l.Linea,
                    Ubicacion = l.Ubicacion,
                    Existencia = l.Existencia ?? 0, // ya es int
                    Max = null,
                    Min = null,
                    Poc = null,
                    Proveedor = l.Proveedor,
                    TMoneda = l.MonedaTxt,
                    Moneda = l.Moneda,
                    PrecioU = l.PrecioU,
                    Estacion = l.Estacion,
                    Requester = l.Requester,
                    Turno = l.Turno,
                    Po = vm.NumeroPo,
                    FechaRegistro = DateTime.UtcNow,
                    LastUpdate = DateTime.UtcNow,

                    StatusMg = "PENDING",
                    StatusSp = "PENDING",
                    StatusReview = "SUBMITTED",
                    Estatus = string.IsNullOrWhiteSpace(l.EstatusInventario) ? "PENDIENTE" : l.EstatusInventario
                };
                _db.Inventario.Add(item);
            }

            // ======= ALERTA por EXISTENTES (NEED_STOCK) =======
            if (yaExisten.Any())
            {
                var alert = new PoAlerta
                {
                    Po = vm.NumeroPo!,
                    Tipo = "NEED_STOCK",
                    Estado = "OPEN",
                    Usuario = User?.Identity?.Name ?? "system",
                    Comentarios = "PO contiene ítems ya existentes por descripción: cargar existencia desde PO."
                };
                foreach (var l in yaExisten)
                {
                    alert.Detalles.Add(new PoAlertaDet
                    {
                        LineNum = l.Line_Num,
                        ParteNo = null, // no hay
                        Descripcion = l.Item_Description,
                        CantidadPo = l.Cantidad_Ordenada,
                        CantRecibida = l.Cantidad_Recibida,
                        CantPendiente = l.Cantidad_Pendiente
                    });
                }
                _db.PoAlertas.Add(alert);
            }

            // ======= ALERTA por SIN DESCRIPCION (NEED_CREATE) =======
            if (sinDesc.Any())
            {
                var alert2 = new PoAlerta
                {
                    Po = vm.NumeroPo!,
                    Tipo = "NEED_CREATE",
                    Estado = "OPEN",
                    Usuario = User?.Identity?.Name ?? "system",
                    Comentarios = "Líneas sin descripción: completar/dar de alta manual."
                };
                foreach (var l in sinDesc)
                {
                    alert2.Detalles.Add(new PoAlertaDet
                    {
                        LineNum = l.Line_Num,
                        ParteNo = null,
                        Descripcion = l.Item_Description,
                        CantidadPo = l.Cantidad_Ordenada,
                        CantRecibida = l.Cantidad_Recibida,
                        CantPendiente = l.Cantidad_Pendiente
                    });
                }
                _db.PoAlertas.Add(alert2);
            }

            await _db.SaveChangesAsync();

            TempData["ok"] =
                $"PO {vm.NumeroPo}: creados {paraCrear.Count}" +
                (yaExisten.Any() ? $", {yaExisten.Count} existentes (alerta NEED_STOCK)" : "") +
                (sinDesc.Any() ? $", {sinDesc.Count} sin descripción (alerta NEED_CREATE)" : "") + ".";
            return RedirectToAction(nameof(ManagerPoInbox));
        }

        // Solo registra la alerta; (opcional) puedes renderizar una vista tipo CrearDesdePO para sumar stock a los que sí existan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarExistenciasDesdePO(string numeroPo)
        {
            if (string.IsNullOrWhiteSpace(numeroPo))
            {
                TempData["error"] = "Debes proporcionar un número de PO.";
                return RedirectToAction(nameof(AgregarExistenciasBuscar));
            }

            try
            {
                var lineas = await _poSvc.ObtenerLineasPorPoAsync(numeroPo);

                var partesPo = lineas
                    .Where(l => !string.IsNullOrWhiteSpace(l.ParteNo))
                    .Select(l => l.ParteNo!.Trim().ToUpper())
                    .Distinct()
                    .ToList();

                var partesInv = await _db.Inventario
                    .Where(i => i.ParteNo != null && partesPo.Contains(i.ParteNo.ToUpper()))
                    .Select(i => i.ParteNo!.ToUpper())
                    .ToListAsync();

                var noExisten = lineas
                    .Where(l => !partesInv.Contains((l.ParteNo ?? "").Trim().ToUpper()))
                    .ToList();

                if (noExisten.Any())
                {
                    var alert = new PoAlerta
                    {
                        Po = numeroPo,
                        Tipo = "NEED_CREATE",
                        Estado = "OPEN",
                        Usuario = User?.Identity?.Name ?? "system",
                        Comentarios = "PO con ítems que no existen: dar de alta desde PO."
                    };

                    foreach (var l in noExisten)
                    {
                        alert.Detalles.Add(new PoAlertaDet
                        {
                            LineNum = l.Line_Num,
                            ParteNo = l.ParteNo,
                            Descripcion = l.Item_Description,
                            CantidadPo = (int?)l.Cantidad_Ordenada,
                            CantRecibida = (int?)l.Cantidad_Recibida,
                            CantPendiente = (int?)l.Cantidad_Pendiente
                        });
                    }

                    _db.PoAlertas.Add(alert);
                    await _db.SaveChangesAsync();

                    TempData["ok"] = $"PO {numeroPo}: se registró alerta NEED_CREATE por {noExisten.Count} ítems inexistentes.";
                }
                else
                {
                    TempData["ok"] = $"PO {numeroPo}: todos los ítems existen en inventario.";
                }

                // Aquí podrías redirigir a una pantalla que permita sumar existencias a los que sí existen
                return RedirectToAction(nameof(AgregarExistenciasBuscar), new { q = "" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al revisar existencias por PO {po}", numeroPo);
                TempData["error"] = "No se pudo consultar Oracle o procesar la PO.";
                return RedirectToAction(nameof(AgregarExistenciasBuscar));
            }
        }

        [HttpGet]
        public async Task<IActionResult> PoAlertasInbox(string? estado = "OPEN")
        {
            var q = _db.PoAlertas.Include(a => a.Detalles).AsQueryable();
            if (!string.IsNullOrWhiteSpace(estado))
                q = q.Where(a => a.Estado == estado);

            var lista = await q.OrderByDescending(a => a.Fecha).Take(200).ToListAsync();
            ViewBag.Estado = estado;
            return View(lista);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PoAlertaResolver(int id, string? comentarios)
        {
            var a = await _db.PoAlertas.FindAsync(id);
            if (a == null) return NotFound();
            a.Estado = "RESOLVED";
            a.Comentarios = string.IsNullOrWhiteSpace(comentarios) ? a.Comentarios : comentarios;
            await _db.SaveChangesAsync();
            TempData["ok"] = "Alerta marcada como resuelta.";
            return RedirectToAction(nameof(PoAlertasInbox));
        }


        // ====== BOTÓN: procesar alerta NEED_STOCK ======
        [HttpGet]
        public async Task<IActionResult> ProcesarNeedStock(int id)
        {
            var alerta = await _db.PoAlertas
                .Include(a => a.Detalles)
                .FirstOrDefaultAsync(a => a.IdAlerta == id && a.Tipo == "NEED_STOCK");
            if (alerta == null) return NotFound();

            // Claves de descripción normalizadas desde la alerta
            var descKeys = alerta.Detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Descripcion))
                .Select(d => NormDesc(d.Descripcion))
                .Distinct()
                .ToList();

            // Base: publicados
            var baseQuery = _db.Inventario
                .Where(i => i.FlgStock == true
                         && i.StatusMg == "APPROVED"
                         && i.StatusSp == "APPROVED"
                         && i.Estatus == "ACTIVO");

            List<InventarioItem> publicados;
            if (descKeys.Any())
            {
                // 1) trae candidatos con descripción no nula desde SQL
                var candidatos = await baseQuery
                    .Where(i => i.Descripcion != null)
                    .Select(i => new { Item = i, i.Descripcion })
                    .ToListAsync();

                // 2) filtra en memoria usando NormDesc (EF no puede traducirlo)
                publicados = candidatos
                    .Where(x => descKeys.Contains(NormDesc(x.Descripcion)))
                    .Select(x => x.Item)
                    .OrderBy(i => i.Descripcion)
                    .ToList();
            }
            else
            {
                // Fallback por PO (si la alerta no trae descripciones)
                publicados = await baseQuery
                    .Where(i => i.Po == alerta.Po)
                    .OrderBy(i => i.Descripcion)
                    .ToListAsync();
            }

            // Recibida por descripción (desde la alerta), ya en memoria
            var recibidaPorDesc = alerta.Detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Descripcion))
                .GroupBy(d => NormDesc(d.Descripcion))
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(x => x.CantRecibida ?? 0) // int? en modelo de alerta
                );

            var list = new List<NeedStockItemVm>();
            foreach (var it in publicados)
            {
                var key = NormDesc(it.Descripcion);
                var recibida = recibidaPorDesc.TryGetValue(key, out var r) ? r : 0;

                list.Add(new NeedStockItemVm
                {
                    ItemId = it.IdNo,
                    ParteNo = it.ParteNo,
                    Descripcion = it.Descripcion,
                    ExistenciaActual = it.Existencia ?? 0,        // int?
                    Sugerida = recibida > 0 ? recibida : (int?)null,
                    Cantidad = recibida > 0 ? recibida : (int?)null,
                    Selected = recibida > 0
                });
            }

            var vm = new NeedStockVm { AlertaId = id, Po = alerta.Po, Items = list };
            return View(vm);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcesarNeedStock(NeedStockVm vm)
        {
            if (vm?.Items == null || vm.Items.Count == 0)
            {
                ModelState.AddModelError("", "No hay ítems a procesar.");
                return View(vm);
            }

            var user = User?.Identity?.Name ?? "usuario@intra";
            int ok = 0;

            foreach (var x in vm.Items.Where(x => x.Selected && x.Cantidad.HasValue && x.Cantidad.Value > 0))
            {
                await _stockSvc.AgregarExistenciasAsync(
                    x.ItemId, x.Cantidad!.Value,
                    $"PO {vm.Po}", x.Comentarios, user);
                ok++;
            }

            var alerta = await _db.PoAlertas.FindAsync(vm.AlertaId);
            if (alerta != null) alerta.Estado = "RESOLVED";
            await _db.SaveChangesAsync();

            TempData["ok"] = $"PO {vm.Po}: cargada existencia a {ok} ítem(s).";
            return RedirectToAction(nameof(PoAlertasInbox));
        }

        // ====== BOTÓN: procesar alerta NEED_CREATE ======
        [HttpGet]
        public async Task<IActionResult> ProcesarNeedCreate(int id)
        {
            var alerta = await _db.PoAlertas
                .Include(a => a.Detalles)
                .FirstOrDefaultAsync(a => a.IdAlerta == id && a.Tipo == "NEED_CREATE");
            if (alerta == null) return NotFound();

            var partesAlerta = alerta.Detalles
                .Select(d => (d.ParteNo ?? "").Trim().ToUpper())
                .Where(s => s != "").Distinct().ToList();

            // Re-consulta Oracle para la PO
            var lineasPo = await _poSvc.ObtenerLineasPorPoAsync(alerta.Po);

            // Filtra a las partes de la alerta que SIGUEN sin existir
            var partesInv = await _db.Inventario
                .Where(i => i.ParteNo != null)
                .Select(i => i.ParteNo!.ToUpper())
                .ToListAsync();

            var faltantes = lineasPo
                .Where(l => !string.IsNullOrWhiteSpace(l.ParteNo)
                         && partesAlerta.Contains(l.ParteNo!.Trim().ToUpper())
                         && !partesInv.Contains(l.ParteNo!.Trim().ToUpper()))
                .ToList();

            // Prellenar (igual que CrearDesdePO)
            foreach (var l in faltantes)
            {
                l.Descripcion = l.Item_Description;
                l.Existencia = l.Cantidad_Recibida; // Existencia = recibida
                l.EstatusInventario = "PENDIENTE";
                l.Seleccionado = true;
            }

            var vm = new CreateDesdePoVm
            {
                NumeroPo = alerta.Po,
                Lineas = faltantes
            };

            return View("ProcesarNeedCreate", vm); // vista específica
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarNeedCreate(CreateDesdePoVm vm)
        {
            if (vm.Lineas == null || vm.Lineas.Count == 0)
            {
                ModelState.AddModelError("", "No hay líneas a crear.");
                return View("ProcesarNeedCreate", vm);
            }

            var paraCrear = vm.Lineas
                .Where(l => l.Seleccionado
                         && !string.IsNullOrWhiteSpace(l.ParteNo)
                         && l.Existencia.HasValue && l.Existencia.Value > 0)
                .ToList();

            if (!paraCrear.Any())
            {
                ModelState.AddModelError("", "Selecciona al menos una línea con existencia > 0.");
                return View("ProcesarNeedCreate", vm);
            }

            foreach (var l in paraCrear)
            {
                var item = new InventarioItem
                {
                    ParteNo = l.ParteNo,
                    Linea = l.Linea,
                    Descripcion = l.Descripcion,
                    Ubicacion = l.Ubicacion,
                    Existencia = l.Existencia,
                    Max = null,
                    Min = null,
                    Poc = null,
                    Proveedor = l.Proveedor,
                    TMoneda = l.MonedaTxt,
                    Moneda = l.Moneda,
                    PrecioU = l.PrecioU,
                    Estacion = l.Estacion,
                    Requester = l.Requester,
                    Turno = l.Turno,
                    Po = vm.NumeroPo,
                    FechaRegistro = DateTime.UtcNow,
                    LastUpdate = DateTime.UtcNow,

                    StatusMg = "PENDING",
                    StatusSp = "PENDING",
                    StatusReview = "SUBMITTED",
                    Estatus = string.IsNullOrWhiteSpace(l.EstatusInventario) ? "PENDIENTE" : l.EstatusInventario
                };

                _db.Inventario.Add(item);
            }

            // Marca la alerta como resuelta (ya se dio de alta)
            var alerta = await _db.PoAlertas
                .FirstOrDefaultAsync(a => a.Po == vm.NumeroPo && a.Tipo == "NEED_CREATE" && a.Estado == "OPEN");
            if (alerta != null) alerta.Estado = "RESOLVED";

            await _db.SaveChangesAsync();

            TempData["ok"] = $"PO {vm.NumeroPo}: creados {paraCrear.Count} ítems faltantes (enviados a aprobación).";
            return RedirectToAction(nameof(PoAlertasInbox));
        }



        // =============== MANAGER ===============
        [HttpGet]
        public async Task<IActionResult> ManagerInbox()
        {
            var pendientes = await _db.Inventario
                .Where(x => x.StatusMg == "PENDING" && (x.StatusReview == "SUBMITTED" || x.StatusReview == "MANAGER_RETURNED"))
                .OrderBy(x => x.FechaRegistro)
                .ToListAsync();

            return View(pendientes);
        }

        [HttpGet]
        public async Task<IActionResult> ReviewMg(int id)
        {
            var item = await _db.Inventario.FindAsync(id);
            if (item == null) return NotFound();

            // Sólo permitir revisar si está pendiente del manager
            if (item.StatusMg != "PENDING")
                return BadRequest("Este item no está pendiente para Manager.");

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MgDecision(int id, string decision, string? comments)
        {
            var item = await _db.Inventario.FindAsync(id);
            if (item == null) return NotFound();

            if (item.StatusMg != "PENDING")
                return BadRequest("El item ya fue atendido por Manager.");

            // Simula usuario de dominio:
            var currentUser = User?.Identity?.Name ?? "manager@intra";

            switch ((decision ?? "").ToUpperInvariant())
            {
                case "APPROVE":
                    item.StatusMg = "APPROVED";
                    item.MgUser = currentUser;
                    item.MgDate = DateTime.UtcNow;
                    item.MgComments = comments;
                    item.StatusReview = "READY_SP"; // pasa a Refacciones
                    break;

                case "REJECT":
                    item.StatusMg = "REJECTED";
                    item.MgUser = currentUser;
                    item.MgDate = DateTime.UtcNow;
                    item.MgComments = comments;
                    item.StatusReview = "REJECTED";
                    item.Estatus = "RECHAZADO";
                    break;

                case "RETURN":
                    item.StatusMg = "RETURNED";
                    item.MgUser = currentUser;
                    item.MgDate = DateTime.UtcNow;
                    item.MgComments = comments;
                    item.StatusReview = "MANAGER_RETURNED"; // vuelve al solicitante para editar
                    break;

                default:
                    return BadRequest("Decisión inválida.");
            }

            await _db.SaveChangesAsync();
            TempData["ok"] = "Decisión de Manager registrada.";
            return RedirectToAction(nameof(ManagerInbox));
        }


        // =============== REFACCIONES ===============
        [HttpGet]
        public async Task<IActionResult> RefaccionesInbox()
        {
            var pendientes = await _db.Inventario
                .Where(x => x.StatusMg == "APPROVED" && x.StatusSp == "PENDING" && x.StatusReview == "READY_SP")
                .OrderBy(x => x.FechaRegistro)
                .ToListAsync();

            return View(pendientes);
        }

        [HttpGet]
        public async Task<IActionResult> ReviewSp(int id)
        {
            var item = await _db.Inventario.FindAsync(id);
            if (item == null) return NotFound();

            if (!(item.StatusMg == "APPROVED" && item.StatusSp == "PENDING"))
                return BadRequest("Este item no está listo para Refacciones.");

            // Aquí Refacciones puede editar campos: Ubicacion, Max, Min, Poc, Marca, ClasificacionAbc, etc.
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SpDecision(int id, string decision, string? comments, InventarioItem cambios)
        {
            var item = await _db.Inventario.FindAsync(id);
            if (item == null) return NotFound();

            if (!(item.StatusMg == "APPROVED" && item.StatusSp == "PENDING"))
                return BadRequest("Este item no está listo para Refacciones.");

            // Actualiza campos de Refacciones (los que pusiste en el formulario):
            item.Ubicacion = cambios.Ubicacion;
            item.Max = cambios.Max;
            item.Min = cambios.Min;
            item.Poc = cambios.Poc;
            item.Marca = cambios.Marca;
            item.ClasificacionAbc = cambios.ClasificacionAbc;
            item.Proveedor = cambios.Proveedor;
            item.PrecioU = cambios.PrecioU;
            item.TMoneda = cambios.TMoneda;
            item.Moneda = cambios.Moneda;
            item.LastUpdate = DateTime.UtcNow;

            var currentUser = User?.Identity?.Name ?? "refacciones@intra";

            switch ((decision ?? "").ToUpperInvariant())
            {
                case "APPROVE":
                    item.StatusSp = "APPROVED";
                    item.SpUser = currentUser;
                    item.SpDate = DateTime.UtcNow;
                    item.SpComments = comments;

                    item.StatusReview = "PUBLISHED";   // ya se publica
                    item.Estatus = "ACTIVO";      // visible en inventario
                    break;

                case "REJECT":
                    item.StatusSp = "REJECTED";
                    item.SpUser = currentUser;
                    item.SpDate = DateTime.UtcNow;
                    item.SpComments = comments;

                    item.StatusReview = "REJECTED";
                    item.Estatus = "RECHAZADO";
                    break;

                case "RETURN":
                    item.StatusSp = "RETURNED";
                    item.SpUser = currentUser;
                    item.SpDate = DateTime.UtcNow;
                    item.SpComments = comments;

                    item.StatusReview = "REFACCIONES_RETURNED"; // vuelve al solicitante
                    break;

                default:
                    return BadRequest("Decisión inválida.");
            }

            await _db.SaveChangesAsync();
            TempData["ok"] = "Decisión de Refacciones registrada.";
            return RedirectToAction(nameof(RefaccionesInbox));
        }


        // =============== RESUBMIT (cuando devuelven al usuario) ===============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resubmit(int id)
        {
            var item = await _db.Inventario.FindAsync(id);
            if (item == null) return NotFound();

            if (item.StatusReview is "MANAGER_RETURNED" or "REFACCIONES_RETURNED")
            {
                item.StatusMg = "PENDING";
                item.StatusSp = "PENDING";
                item.StatusReview = "SUBMITTED";
                item.LastUpdate = DateTime.UtcNow;

                await _db.SaveChangesAsync();
                TempData["ok"] = "Solicitud reenviada a revisión del Manager.";
            }
            else
            {
                TempData["ok"] = "El item no está en estado devuelto.";
            }

            return RedirectToAction(nameof(IndexBorrador));
        }

        // ==================== MANAGER (por PO) ====================
        [HttpGet]
        public async Task<IActionResult> ManagerPoInbox()
        {
            var q = await _db.Inventario
                .Where(x => x.StatusMg == "PENDING" && (x.StatusReview == "SUBMITTED" || x.StatusReview == "MANAGER_RETURNED"))
                .GroupBy(x => x.Po!)
                .Select(g => new PoGroupVm
                {
                    Po = g.Key,
                    Total = g.Count(),
                    PendMg = g.Count(x => x.StatusMg == "PENDING"),
                    UltimaActualizacion = g.Max(x => x.LastUpdate)
                })
                .OrderBy(g => g.Po)
                .ToListAsync();

            return View(q);
        }

        [HttpGet]
        public async Task<IActionResult> ReviewPoMg(string po)
        {
            var items = await _db.Inventario
                .Where(x => x.Po == po && x.StatusMg == "PENDING")
                .OrderBy(x => x.IdNo)
                .ToListAsync();

            if (!items.Any()) return NotFound("No hay líneas pendientes para Manager en ese PO.");
            ViewBag.Po = po;
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MgPoDecision(string po, string decision, string? comments)
        {
            var items = await _db.Inventario
                .Where(x => x.Po == po && x.StatusMg == "PENDING")
                .ToListAsync();
            if (!items.Any())
            {
                TempData["ok"] = "Nada que procesar para ese PO.";
                return RedirectToAction(nameof(ManagerPoInbox));
            }

            var currentUser = User?.Identity?.Name ?? "manager@intra";
            await using var tx = await _db.Database.BeginTransactionAsync();

            switch ((decision ?? "").ToUpperInvariant())
            {
                case "APPROVE":
                    foreach (var i in items)
                    {
                        i.StatusMg = "APPROVED";
                        i.MgUser = currentUser;
                        i.MgDate = DateTime.UtcNow;
                        i.MgComments = comments;
                        i.StatusReview = "READY_SP";
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                case "REJECT":
                    foreach (var i in items)
                    {
                        i.StatusMg = "REJECTED";
                        i.MgUser = currentUser;
                        i.MgDate = DateTime.UtcNow;
                        i.MgComments = comments;
                        i.StatusReview = "REJECTED";
                        i.Estatus = "RECHAZADO";
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                case "RETURN":
                    foreach (var i in items)
                    {
                        i.StatusMg = "RETURNED";
                        i.MgUser = currentUser;
                        i.MgDate = DateTime.UtcNow;
                        i.MgComments = comments;
                        i.StatusReview = "MANAGER_RETURNED";
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                default:
                    return BadRequest("Decisión inválida.");
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["ok"] = $"PO {po}: decisión de Manager aplicada a {items.Count} ítems.";
            return RedirectToAction(nameof(ManagerPoInbox));
        }


        // ==================== REFACCIONES (por PO) ====================
        [HttpGet]
        public async Task<IActionResult> RefaccionesPoInbox()
        {
            var q = await _db.Inventario
                .Where(x => x.StatusMg == "APPROVED" && x.StatusSp == "PENDING" && x.StatusReview == "READY_SP")
                .GroupBy(x => x.Po!)
                .Select(g => new PoGroupVm
                {
                    Po = g.Key,
                    Total = g.Count(),
                    PendMg = 0,
                    UltimaActualizacion = g.Max(x => x.LastUpdate)
                })
                .OrderBy(g => g.Po)
                .ToListAsync();

            return View(q);
        }

        [HttpGet]
        public async Task<IActionResult> ReviewPoSp(string po)
        {
            var items = await _db.Inventario
                .Where(x => x.Po == po && x.StatusMg == "APPROVED" && x.StatusSp == "PENDING" && x.StatusReview == "READY_SP")
                .OrderBy(x => x.IdNo)
                .ToListAsync();

            if (!items.Any()) return NotFound("No hay líneas listas para Refacciones en ese PO.");
            ViewBag.Po = po;
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SpPoDecision(string po, string decision, string? comments)
        {
            var items = await _db.Inventario
                .Where(x => x.Po == po && x.StatusMg == "APPROVED" && x.StatusSp == "PENDING" && x.StatusReview == "READY_SP")
                .ToListAsync();
            if (!items.Any())
            {
                TempData["ok"] = "Nada que procesar para ese PO.";
                return RedirectToAction(nameof(RefaccionesPoInbox));
            }

            var currentUser = User?.Identity?.Name ?? "refacciones@intra";
            await using var tx = await _db.Database.BeginTransactionAsync();

            switch ((decision ?? "").ToUpperInvariant())
            {
                case "APPROVE":
                    foreach (var i in items)
                    {
                        i.StatusSp = "APPROVED";
                        i.SpUser = currentUser;
                        i.SpDate = DateTime.UtcNow;
                        i.SpComments = comments;
                        i.StatusReview = "PUBLISHED";
                        i.Estatus = "ACTIVO"; 
                        i.FlgStock = false;
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                case "REJECT":
                    foreach (var i in items)
                    {
                        i.StatusSp = "REJECTED";
                        i.SpUser = currentUser;
                        i.SpDate = DateTime.UtcNow;
                        i.SpComments = comments;
                        i.StatusReview = "REJECTED";
                        i.Estatus = "RECHAZADO";
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                case "RETURN":
                    foreach (var i in items)
                    {
                        i.StatusSp = "RETURNED";
                        i.SpUser = currentUser;
                        i.SpDate = DateTime.UtcNow;
                        i.SpComments = comments;
                        i.StatusReview = "REFACCIONES_RETURNED";
                        i.LastUpdate = DateTime.UtcNow;
                    }
                    break;

                default:
                    return BadRequest("Decisión inválida.");
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["ok"] = $"PO {po}: decisión de Refacciones aplicada a {items.Count} ítems.";
            return RedirectToAction(nameof(RefaccionesPoInbox));
        }


        // ==================== COMPLETAR DATOS (post-aprobación) ====================
        // ====== SELECTOR: lista de POs aprobados por Refacciones ======
        [HttpGet]
        public async Task<IActionResult> CompletarPoSelect()
        {
            var pos = await _db.Inventario
                .Where(x => x.StatusSp == "APPROVED"
                         && (
                                x.FlgStock != true
                             || string.IsNullOrWhiteSpace(x.Ubicacion)
                             || !x.Min.HasValue
                             || !x.Max.HasValue
                            ))
                .GroupBy(x => x.Po!)
                .Select(g => new PoGroupVm
                {
                    Po = g.Key,
                    Total = g.Count(), // ítems pendientes en esa PO
                    PendMg = g.Count(i => i.FlgStock != true), // puedes renombrar la propiedad si quieres
                    UltimaActualizacion = g.Max(i => i.LastUpdate)
                })
                .OrderBy(g => g.Po)
                .ToListAsync();

            return View(pos);
        }


        // ====== GET: mostrar ítems aprobados por Refacciones de ese PO ======
        [HttpGet]
        public async Task<IActionResult> CompletarPo(string po)
        {
            var items = await _db.Inventario
                .Where(x => x.Po == po
                         && x.StatusSp == "APPROVED"
                         && (
                                x.FlgStock != true
                             || string.IsNullOrWhiteSpace(x.Ubicacion)
                             || !x.Min.HasValue
                             || !x.Max.HasValue
                            ))
                .OrderBy(x => x.IdNo)
                .Select(x => new CompletarItemVm
                {
                    IdNo = x.IdNo,
                    ParteNo = x.ParteNo,
                    Descripcion = x.Descripcion,
                    Selected = true,
                    Ubicacion = x.Ubicacion,
                    Max = x.Max,
                    Min = x.Min,
                    Poc = x.Poc,
                    Marca = x.Marca,
                    ClasificacionAbc = x.ClasificacionAbc,
                    Proveedor = x.Proveedor,
                    PrecioU = x.PrecioU,
                    TMoneda = x.TMoneda,
                    Moneda = x.Moneda
                })
                .ToListAsync();

            if (!items.Any())
            {
                TempData["ok"] = $"La PO {po} ya está completa.";
                return RedirectToAction(nameof(CompletarPoSelect));
            }

            return View(new CompletarPoVm { Po = po, Items = items });
        }


        // ====== POST: actualizar SOLO los ítems seleccionados ======
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompletarPo(CompletarPoVm vm)
        {
            if (vm?.Items == null || vm.Items.Count == 0)
            {
                ModelState.AddModelError("", "No hay elementos a actualizar.");
                return View(vm);
            }

            var selectedIds = vm.Items.Where(i => i.Selected).Select(i => i.IdNo).ToList();
            if (selectedIds.Count == 0)
            {
                ModelState.AddModelError("", "Selecciona al menos un ítem.");
                return View(vm);
            }

            var dbItems = await _db.Inventario
                .Where(x => x.Po == vm.Po && selectedIds.Contains(x.IdNo) && x.StatusSp == "APPROVED")
                .ToListAsync();

            foreach (var src in vm.Items.Where(i => i.Selected))
            {
                var dst = dbItems.FirstOrDefault(x => x.IdNo == src.IdNo);
                if (dst == null) continue;

                dst.Ubicacion = src.Ubicacion;
                dst.Max = src.Max;
                dst.Min = src.Min;
                dst.Poc = src.Poc;
                dst.Marca = src.Marca;
                dst.ClasificacionAbc = src.ClasificacionAbc;
                dst.Proveedor = src.Proveedor;
                dst.PrecioU = src.PrecioU;
                dst.TMoneda = src.TMoneda;
                dst.Moneda = src.Moneda;

                bool completos = !string.IsNullOrWhiteSpace(dst.Ubicacion)
                                 && dst.Min.HasValue && dst.Max.HasValue;

                dst.FlgStock = completos;    // visible si cumple
                dst.LastUpdate = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            var publicados = dbItems.Count(i => i.FlgStock == true);
            TempData["ok"] = $"PO {vm.Po}: información actualizada; publicados {publicados} ítems.";

            // 👇 ¿Quedan pendientes en esa PO?
            bool quedanPendientes = await _db.Inventario.AnyAsync(x =>
                x.Po == vm.Po
                && x.StatusSp == "APPROVED"
                && (
                       x.FlgStock != true
                    || string.IsNullOrWhiteSpace(x.Ubicacion)
                    || !x.Min.HasValue
                    || !x.Max.HasValue
                   ));

            if (!quedanPendientes)
                return RedirectToAction(nameof(CompletarPoSelect));

            return RedirectToAction(nameof(CompletarPo), new { po = vm.Po });
        }


        // GET: formulario
        [HttpGet]
        public IActionResult AgregarExistenciasDesdePo()
        {
            return View(new AddStockDesdePoVm());
        }

        // POST: buscar en Oracle y armar VM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarExistenciasDesdePo(AddStockDesdePoVm vm)
        {
            if (!ModelState.IsValid) return View(vm);

            try
            {
                // 1) Trae líneas de Oracle por PO
                var lineas = await _poSvc.ObtenerLineasPorPoAsync(vm.NumeroPo);

                // 2) Claves de descripción (normalizadas) desde Oracle
                var descPoKeys = lineas
                    .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                    .Select(l => NormDesc(l.Item_Description))
                    .Distinct()
                    .ToList();

                // 3) Candidatos publicados por PO (materializa desde SQL)
                var candidatos = await _db.Inventario
                    .Where(i => i.FlgStock == true
                             && i.StatusMg == "APPROVED"
                             && i.StatusSp == "APPROVED"
                             && i.Estatus == "ACTIVO"
                             && i.Po == vm.NumeroPo)
                    .ToListAsync();

                // 4) Filtra en memoria por descripción normalizada (si Oracle trajo descripciones)
                List<InventarioItem> existentes;
                if (descPoKeys.Any())
                {
                    existentes = candidatos
                        .Where(i => !string.IsNullOrWhiteSpace(i.Descripcion)
                                 && descPoKeys.Contains(NormDesc(i.Descripcion)))
                        .ToList();
                }
                else
                {
                    // Fallback: si Oracle vino sin descripciones, usa solo la coincidencia por PO
                    existentes = candidatos;
                }

                // 5) Recibida por descripción (desde Oracle), indexada por desc normalizada
                var recPorDesc = lineas
                    .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                    .GroupBy(l => NormDesc(l.Item_Description))
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Cantidad_Recibida)); // int

                // 6) Arma la grilla para sumar existencias
                var itemsVm = new List<StockDesdePoItemVm>();
                foreach (var it in existentes)
                {
                    var key = NormDesc(it.Descripcion);
                    var rec = recPorDesc.TryGetValue(key, out var v) ? v : 0;

                    // Ya ingresado antes por esa misma PO (kardex IN con esa referencia)
                    var ya = await _db.Movimientos
                        .Where(m => m.ItemId == it.IdNo && m.Tipo == "IN" && m.Referencia == $"PO {vm.NumeroPo}")
                        .SumAsync(m => (int?)m.Cantidad ?? 0);

                    var sug = Math.Max(0, rec - ya);

                    itemsVm.Add(new StockDesdePoItemVm
                    {
                        ItemId = it.IdNo,
                        ParteNo = it.ParteNo,
                        Descripcion = it.Descripcion,
                        ExistenciaActual = it.Existencia ?? 0,
                        Recibida = rec,
                        YaIngresada = ya,
                        Sugerida = sug,
                        Cantidad = sug > 0 ? sug : null,
                        Selected = sug > 0
                    });
                }

                // 7) Faltantes: descripciones de Oracle que no están en los publicados encontrados
                var descInvPub = existentes
                    .Where(i => !string.IsNullOrWhiteSpace(i.Descripcion))
                    .Select(i => NormDesc(i.Descripcion))
                    .ToHashSet();

                var faltantes = lineas
                    .Where(l => !string.IsNullOrWhiteSpace(l.Item_Description))
                    .Where(l => !descInvPub.Contains(NormDesc(l.Item_Description)))
                    .Select(l => new FaltantePoVm
                    {
                        LineNum = l.Line_Num,
                        ParteNo = null,
                        Descripcion = l.Item_Description,
                        CantidadPo = l.Cantidad_Ordenada,
                        CantRecibida = l.Cantidad_Recibida,
                        CantPendiente = l.Cantidad_Pendiente
                    })
                    .ToList();

                vm.Items = itemsVm.OrderBy(x => x.Descripcion).ToList();
                vm.Faltantes = faltantes;

                // (Opcional) Log para depurar conteos
                _logger.LogInformation("PO {po}: lineasOracle={lo}, candidatosPublicadosPorPO={cp}, existentesPorDesc={ex}, faltantes={fa}",
                    vm.NumeroPo, lineas.Count, candidatos.Count, existentes.Count, faltantes.Count);

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consultando Oracle para PO {po}", vm.NumeroPo);
                ModelState.AddModelError("", "No se pudo consultar Oracle. Verifica la conexión o el número de PO.");
                return View(vm);
            }
        }


        // POST: confirmar (suma existencias + crea alerta por faltantes)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarAgregarExistenciasDesdePo(AddStockDesdePoVm vm)
        {
            if (string.IsNullOrWhiteSpace(vm.NumeroPo))
            {
                ModelState.AddModelError("", "Número de PO requerido.");
                return View("AgregarExistenciasDesdePo", vm);
            }

            // Procesa entradas
            var user = User?.Identity?.Name ?? "usuario@intra";
            int ok = 0;

            foreach (var x in vm.Items.Where(x => x.Selected && x.Cantidad.HasValue && x.Cantidad.Value > 0))
            {
                await _stockSvc.AgregarExistenciasAsync(
                    x.ItemId,
                    x.Cantidad!.Value,
                    $"PO {vm.NumeroPo}",
                    x.Comentarios,
                    user);
                ok++;
            }

            // Si hay faltantes y se pidió auto alerta, crea/actualiza NEED_CREATE
            if (vm.AutoCrearAlerta && vm.Faltantes != null && vm.Faltantes.Count > 0)
            {
                var alerta = await _db.PoAlertas
                    .Include(a => a.Detalles)
                    .FirstOrDefaultAsync(a => a.Po == vm.NumeroPo && a.Tipo == "NEED_CREATE" && a.Estado == "OPEN");

                if (alerta == null)
                {
                    alerta = new PoAlerta
                    {
                        Po = vm.NumeroPo,
                        Tipo = "NEED_CREATE",
                        Estado = "OPEN",
                        Usuario = user,
                        Comentarios = "PO con ítems que no existen en Inventario."
                    };
                    _db.PoAlertas.Add(alerta);
                }

                // Agrega detalles (evita duplicados por ParteNo/LineNum)
                var existentesKeys = alerta.Detalles
                    .Select(d => $"{d.LineNum}|{(d.ParteNo ?? "").Trim().ToUpper()}")
                    .ToHashSet();

                foreach (var f in vm.Faltantes)
                {
                    var key = $"{f.LineNum}|{(f.ParteNo ?? "").Trim().ToUpper()}";
                    if (existentesKeys.Contains(key)) continue;

                    alerta.Detalles.Add(new PoAlertaDet
                    {
                        LineNum = f.LineNum,
                        ParteNo = f.ParteNo,
                        Descripcion = f.Descripcion,
                        CantidadPo = f.CantidadPo,
                        CantRecibida = f.CantRecibida,
                        CantPendiente = f.CantPendiente
                    });
                }

                await _db.SaveChangesAsync();
            }

            TempData["ok"] = $"PO {vm.NumeroPo}: existencias cargadas en {ok} ítem(s)."
                           + (vm.Faltantes?.Count > 0 ? $" Se registró alerta NEED_CREATE por {vm.Faltantes.Count} faltante(s)." : "");

            return RedirectToAction(nameof(AgregarExistenciasBuscar), new { q = vm.NumeroPo });
        }





        // Index normal (solo referencia)
        public async Task<IActionResult> Index()
        {
            var data = await _db.Inventario
                .Where(x => x.StatusMg == "APPROVED"
                         && x.StatusSp == "APPROVED"
                         && x.Estatus == "ACTIVO"
                         && x.FlgStock == true)   
                .OrderByDescending(x => x.LastUpdate)
                .Take(500)
                .ToListAsync();

            return View(data);
        }


        [HttpGet]
        public async Task<IActionResult> IndexBorrador()
        {
            var user = User?.Identity?.Name;

            var borradores = await _db.Inventario
                .Where(x => x.StatusReview == "MANAGER_RETURNED" || x.StatusReview == "REFACCIONES_RETURNED")
                // si quieres filtrar por solicitante:
                // .Where(x => x.Requester == user)
                .OrderByDescending(x => x.LastUpdate)
                .ToListAsync();

            return View(borradores);
        }

        // Buscar ítems publicados
        [HttpGet]
        public async Task<IActionResult> AgregarExistenciasBuscar(string? q)
        {
            var query = _db.Inventario
                .Where(x => x.FlgStock == true
                         && x.StatusMg == "APPROVED"
                         && x.StatusSp == "APPROVED"
                         && x.Estatus == "ACTIVO");

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x =>
                    (x.ParteNo ?? "").Contains(q) ||
                    (x.Descripcion ?? "").Contains(q) ||
                    (x.Po ?? "").Contains(q));

            var items = await query
                .OrderBy(x => x.ParteNo)
                .Take(100)
                .ToListAsync();

            ViewBag.Q = q;
            return View(items);
        }

        // Formulario de entrada
        [HttpGet]
        public async Task<IActionResult> AddExistencias(int id)
        {
            var x = await _db.Inventario.FirstOrDefaultAsync(i => i.IdNo == id);
            if (x == null) return NotFound();
            if (x.FlgStock != true || x.StatusSp != "APPROVED" || x.StatusMg != "APPROVED" || x.Estatus != "ACTIVO")
                return BadRequest("El item no está publicado.");

            var vm = new AddExistenciasVm
            {
                IdNo = x.IdNo,
                ParteNo = x.ParteNo,
                Descripcion = x.Descripcion,
                ExistenciaActual = x.Existencia
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddExistencias(AddExistenciasVm vm)
        {
            if (!ModelState.IsValid) return View(vm);

            try
            {
                var user = User?.Identity?.Name ?? "usuario@intra";
                await _stockSvc.AgregarExistenciasAsync(vm.IdNo, vm.Cantidad, vm.Referencia, vm.Comentarios, user);

                TempData["ok"] = $"Se agregaron {vm.Cantidad:N2} piezas al item {vm.ParteNo}.";
                return RedirectToAction(nameof(AgregarExistenciasBuscar), new { q = vm.ParteNo });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al agregar existencias al item {itemId}", vm.IdNo);
                ModelState.AddModelError("", ex.Message);
                return View(vm);
            }
        }




    }
}
