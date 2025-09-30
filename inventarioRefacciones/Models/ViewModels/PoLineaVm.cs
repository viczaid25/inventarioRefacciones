namespace inventarioRefacciones.Models.ViewModels
{
    public class PoLineaVm
    {
        public string Num_Oc { get; set; } = "";
        public int Line_Num { get; set; }
        public string Item_Description { get; set; } = "";
        public int Cantidad_Ordenada { get; set; }
        public int Cantidad_Recibida { get; set; }
        public int Cantidad_Pendiente { get; set; }
        public string Estatus { get; set; } = "";

        // Campos para completar antes de guardar en SQL Server
        public bool Seleccionado { get; set; } = true;
        public string? ParteNo { get; set; }
        public string? Linea { get; set; }
        public string? Descripcion { get; set; }
        public string? Ubicacion { get; set; }
        public int? Existencia { get; set; }
        public string? EstatusInventario { get; set; }
        public string? Estacion { get; set; }
        public string? Requester { get; set; }
        public string? Turno { get; set; }
        public string? Proveedor { get; set; }
        public decimal? PrecioU { get; set; }
        public string? MonedaTxt { get; set; }
        public int? Moneda { get; set; }
    }
}
