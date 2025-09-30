using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace inventarioRefacciones.Models.ViewModels
{
    public class CreateDesdePoVm
    {
        [Required(ErrorMessage = "Ingresa un número de PO")]
        public string NumeroPo { get; set; } = "";
        public List<PoLineaVm> Lineas { get; set; } = new();
    }
}
