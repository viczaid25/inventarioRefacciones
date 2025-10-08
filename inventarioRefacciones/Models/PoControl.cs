using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventarioRefacciones.Models
{
    [Table("INV_PO_CONTROL")]
    public class PoControl
    {
        [Key]
        [Column("PO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string Po { get; set; } = "";

        // Paso 1: existencias desde PO
        [Column("ADDSTOCK_DONE", TypeName = "bit")]
        public bool AddStockDone { get; set; }

        [Column("ADDSTOCK_USER", TypeName = "varchar(255)")]
        public string? AddStockUser { get; set; }

        [Column("ADDSTOCK_DATE", TypeName = "datetime2")]
        public DateTime? AddStockDate { get; set; }

        // Habilitación para Crear desde PO (si hubo faltantes)
        [Column("CREATE_ALLOWED", TypeName = "bit")]
        public bool CreateAllowed { get; set; }

        [Column("MISSING_COUNT", TypeName = "int")]
        public int MissingCount { get; set; }

        // Paso 2: crear desde PO (solo faltantes)
        [Column("CREATE_USED", TypeName = "bit")]
        public bool CreateUsed { get; set; }

        [Column("CREATE_USER", TypeName = "varchar(255)")]
        public string? CreateUser { get; set; }

        [Column("CREATE_DATE", TypeName = "datetime2")]
        public DateTime? CreateDate { get; set; }

        [Timestamp]
        [Column("ROWVERSION")]
        public byte[]? RowVersion { get; set; }
    }
}
