namespace inventarioRefacciones.Models.ViewModels
{
    public class PoGroupVm
    {
        public string Po { get; set; } = "";
        public int Total { get; set; }
        public int PendMg { get; set; }
        public DateTime? UltimaActualizacion { get; set; }
    }
}
