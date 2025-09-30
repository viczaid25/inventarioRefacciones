namespace inventarioRefacciones.Models.ViewModels
{
    public class NeedStockItemVm
    {
        public bool Selected { get; set; } = true;
        public int ItemId { get; set; }
        public string? ParteNo { get; set; }
        public string? Descripcion { get; set; }
        public int ExistenciaActual { get; set; }
        public int? Sugerida { get; set; }   // desde la PO (recibido)
        public int? Cantidad { get; set; }   // editable
        public string? Comentarios { get; set; }
    }

    public class NeedStockVm
    {
        public int AlertaId { get; set; }
        public string Po { get; set; } = "";
        public List<NeedStockItemVm> Items { get; set; } = new();
    }
}
