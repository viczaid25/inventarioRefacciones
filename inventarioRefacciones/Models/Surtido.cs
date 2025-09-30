using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventarioRefacciones.Models
{
    [Table("INV_SURTIDO")]
    public class Surtido
    {
        [Key]
        [Column("ID_SURTIDO")]
        public int IdSurtido { get; set; }

        [Column("FOLIO", TypeName = "varchar(40)")]
        [StringLength(40)]
        public string? Folio { get; set; }

        [Column("USUARIO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Usuario { get; set; }

        [Column("FECHA", TypeName = "datetime2")]
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        // OPEN | COMPLETED | CANCELED
        [Column("STATUS", TypeName = "varchar(15)")]
        [StringLength(15)]
        public string Status { get; set; } = "OPEN";

        [Column("COMENTARIOS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? Comentarios { get; set; }

        public ICollection<SurtidoDet> Detalles { get; set; } = new List<SurtidoDet>();
    }

    [Table("INV_SURTIDO_DET")]
    public class SurtidoDet
    {
        [Key]
        [Column("ID_DET")]
        public int IdDet { get; set; }

        [Column("SURTIDO_ID")]
        public int SurtidoId { get; set; }

        [ForeignKey(nameof(SurtidoId))]
        public Surtido? Surtido { get; set; }

        [Column("ITEM_ID")]
        public int ItemId { get; set; }

        [ForeignKey(nameof(ItemId))]
        public InventarioItem? Item { get; set; }

        [Column("CANTIDAD")]
        public int Cantidad { get; set; }

        [Column("COMENTARIOS", TypeName = "nvarchar(300)")]
        [StringLength(300)]
        public string? Comentarios { get; set; }
    }
}
