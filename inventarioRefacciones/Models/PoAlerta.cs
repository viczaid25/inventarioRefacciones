using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventarioRefacciones.Models
{
    [Table("INV_PO_ALERTA")]
    public class PoAlerta
    {
        [Key]
        [Column("ID_ALERTA")]
        public int IdAlerta { get; set; }

        [Column("PO", TypeName = "varchar(50)")]
        [StringLength(50)]
        public string Po { get; set; } = "";

        // NEED_STOCK: en esa PO hay items que ya existen y requieren sumar stock
        // NEED_CREATE: en esa PO hay items que no existen y requieren alta
        [Column("TIPO", TypeName = "varchar(20)")]
        [StringLength(20)]
        public string Tipo { get; set; } = "NEED_STOCK";

        // OPEN | RESOLVED
        [Column("ESTADO", TypeName = "varchar(15)")]
        [StringLength(15)]
        public string Estado { get; set; } = "OPEN";

        [Column("FECHA", TypeName = "datetime2")]
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        [Column("USUARIO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Usuario { get; set; }

        [Column("COMENTARIOS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? Comentarios { get; set; }

        public ICollection<PoAlertaDet> Detalles { get; set; } = new List<PoAlertaDet>();
    }

    [Table("INV_PO_ALERTA_DET")]
    public class PoAlertaDet
    {
        [Key]
        [Column("ID_DET")]
        public int IdDet { get; set; }

        [Column("ALERTA_ID")]
        public int AlertaId { get; set; }

        [ForeignKey(nameof(AlertaId))]
        public PoAlerta? Alerta { get; set; }

        [Column("LINE_NUM")]
        public int? LineNum { get; set; }

        [Column("PARTE_NO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? ParteNo { get; set; }

        [Column("DESCRIPCION", TypeName = "nvarchar(255)")]
        [StringLength(255)]
        public string? Descripcion { get; set; }

        [Column("CANTIDAD_PO")]
        public int? CantidadPo { get; set; }

        [Column("CANT_RECIBIDA")]
        public int? CantRecibida { get; set; }

        [Column("CANT_PENDIENTE")]
        public int? CantPendiente { get; set; }
    }
}
