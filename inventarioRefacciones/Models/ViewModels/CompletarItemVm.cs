using System.ComponentModel.DataAnnotations;

namespace inventarioRefacciones.Models.ViewModels
{
    public class CompletarItemVm
    {
        public int IdNo { get; set; }
        public string? ParteNo { get; set; }
        public string? Descripcion { get; set; }

        // ✅ para elegir qué ítems actualizar
        public bool Selected { get; set; } = true;

        // Campos editables post-aprobación
        public string? Ubicacion { get; set; }
        public int? Max { get; set; }
        public int? Min { get; set; }
        public int? Poc { get; set; }
        public string? Marca { get; set; }
        public string? ClasificacionAbc { get; set; }
        public string? Proveedor { get; set; }
        public decimal? PrecioU { get; set; }
        public string? TMoneda { get; set; }
        public int? Moneda { get; set; }
    }

    public class CompletarPoVm
    {
        [Required]
        public string Po { get; set; } = "";
        public List<CompletarItemVm> Items { get; set; } = new();
    }
}
