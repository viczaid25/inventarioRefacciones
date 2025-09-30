using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventarioRefacciones.Models
{
    [Table("INV_MOVIMIENTOS")]
    public class InventarioMovimiento
    {
        [Key]
        [Column("ID_MOV")]
        public int IdMov { get; set; }

        [Column("ITEM_ID")]
        public int ItemId { get; set; }

        [ForeignKey(nameof(ItemId))]
        public InventarioItem? Item { get; set; }

        // "IN" (entrada), "OUT" (salida), "ADJ" (ajuste)
        [Column("TIPO", TypeName = "varchar(10)")]
        [StringLength(10)]
        public string Tipo { get; set; } = "IN";

        [Column("CANTIDAD")]
        public int Cantidad { get; set; }

        [Column("EXI_ANTES")]
        public int ExiAntes { get; set; }

        [Column("EXI_DESPUES")]
        public int ExiDespues { get; set; }

        [Column("REFERENCIA", TypeName = "varchar(100)")]
        [StringLength(100)]
        public string? Referencia { get; set; }

        [Column("COMENTARIOS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? Comentarios { get; set; }

        [Column("USUARIO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Usuario { get; set; }

        [Column("FECHA", TypeName = "datetime2")]
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        [Timestamp]
        public byte[]? RowVersion { get; set; }

    }
}
