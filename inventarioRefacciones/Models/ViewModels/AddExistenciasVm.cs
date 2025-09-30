using System.ComponentModel.DataAnnotations;

namespace inventarioRefacciones.Models.ViewModels
{
    public class AddExistenciasVm
    {
        public int IdNo { get; set; }
        public string? ParteNo { get; set; }
        public string? Descripcion { get; set; }
        public int? ExistenciaActual { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int Cantidad { get; set; }

        public string? Referencia { get; set; }
        public string? Comentarios { get; set; }
    }
}
