using System.ComponentModel.DataAnnotations;

namespace inventarioRefacciones.Models.ViewModels
{
    public class StockDesdePoItemVm
    {
        public bool Selected { get; set; } = true;

        public int ItemId { get; set; }
        public string? ParteNo { get; set; }
        public string? Descripcion { get; set; }

        public int ExistenciaActual { get; set; }
        public int Recibida { get; set; }        // Oracle (recibida)
        public int YaIngresada { get; set; }     // kardex IN con ref "PO {no}"
        public int Sugerida { get; set; }        // Recibida - YaIngresada (>=0)

        [Range(0, int.MaxValue)]
        public int? Cantidad { get; set; }       // editable
        public string? Comentarios { get; set; }
    }

    public class FaltantePoVm
    {
        public int? LineNum { get; set; }
        public string? ParteNo { get; set; }
        public string? Descripcion { get; set; }
        public int? CantidadPo { get; set; }
        public int? CantRecibida { get; set; }
        public int? CantPendiente { get; set; }
    }

    public class AddStockDesdePoVm
    {
        [Required]
        public string NumeroPo { get; set; } = "";

        public List<StockDesdePoItemVm> Items { get; set; } = new();
        public List<FaltantePoVm> Faltantes { get; set; } = new();

        public bool AutoCrearAlerta { get; set; } = true;
    }
}
