using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventarioRefacciones.Models
{
    [Table("TU_TABLA_INVENTARIO")] // <-- cambia por el nombre real de la tabla en SQL Server
    public class InventarioItem
    {
        [Key]
        [Column("ID_NO")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdNo { get; set; }

        [Column("PARTE_NO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? ParteNo { get; set; }

        [Column("LINEA", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Linea { get; set; }

        [Column("DESCRIPCION", TypeName = "nvarchar(255)")]
        [StringLength(255)]
        public string? Descripcion { get; set; }

        [Column("UBICACION", TypeName = "nvarchar(255)")]
        [StringLength(255)]
        public string? Ubicacion { get; set; }

        // Cantidades: si deseas enteros, cambia a int y quita TypeName o usa "int"
        [Column("EXISTENCIA")]
        public int? Existencia { get; set; }

        [Column("MAX")]
        public int? Max { get; set; }

        [Column("MIN")]
        public int? Min { get; set; }

        [Column("POC")]
        public int? Poc { get; set; }

        [Column("QTYOC", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? QtyOc { get; set; }

        [Column("MAQUINARIA_GRAL", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? MaquinariaGral { get; set; }

        [Column("MAQUINADO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Maquinado { get; set; }

        [Column("VALIDACION_QC", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? ValidacionQc { get; set; }

        [Column("CALIBRACION", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Calibracion { get; set; }

        [Column("REF_CALIBRACION", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? RefCalibracion { get; set; }

        [Column("PROVEEDOR", TypeName = "varchar(500)")]
        [StringLength(500)]
        public string? Proveedor { get; set; }

        [Column("T_ENTREGA", TypeName = "varchar(50)")]
        [StringLength(50)]
        public string? TEntrega { get; set; }

        // Precios: escala más fina por si necesitas centavos/decimales
        [Column("PRECIO_U", TypeName = "decimal(18,4)")]
        public decimal? PrecioU { get; set; }

        [Column("PRECIO_CONVERSION", TypeName = "decimal(18,6)")]
        public decimal? PrecioConversion { get; set; }

        [Column("ESTATUS", TypeName = "varchar(20)")]
        [StringLength(20)]
        public string? Estatus { get; set; }

        [Column("MONEDA", TypeName = "int")]
        public int? Moneda { get; set; }

        [Column("T_MONEDA", TypeName = "varchar(5)")]
        [StringLength(5)]
        public string? TMoneda { get; set; }

        [Column("PROVEDORES", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? Provedores { get; set; }

        [Column("MARCA", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Marca { get; set; }

        [Column("CLASIFICACION_ABC", TypeName = "varchar(2255)")]
        [StringLength(2255)]
        public string? ClasificacionAbc { get; set; }

        [Column("PO", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Po { get; set; }

        [Column("ESTACION", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Estacion { get; set; }

        [Column("REQUESTER", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? Requester { get; set; }

        [Column("TURNO", TypeName = "nvarchar(255)")]
        [StringLength(255)]
        public string? Turno { get; set; }

        [Column("FILNAME", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? FilName { get; set; } // nombre de archivo (así viene en BD)

        // "CHARACTER" es palabra reservada; mapea con otro nombre en C#
        [Column("CHARACTER", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? CharacterValue { get; set; }

        [Column("LAST_UPDATE", TypeName = "datetime2")]
        public DateTime? LastUpdate { get; set; }

        [Column("MME_TYPE", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? MmeType { get; set; }

        [Column("DIBUJO", TypeName = "varbinary(max)")]
        public byte[]? Dibujo { get; set; }

        [Column("FLG_EMAIL", TypeName = "bit")]
        public bool? FlgEmail { get; set; }

        [Column("FLG_STOCK", TypeName = "bit")]
        public bool? FlgStock { get; set; }

        [Column("STATUS_MG", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? StatusMg { get; set; }

        [Column("STATUS_SP", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? StatusSp { get; set; }

        [Column("COMENTARIOS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? Comentarios { get; set; }

        [Column("FECHA_REGISTRO", TypeName = "datetime2")]
        public DateTime? FechaRegistro { get; set; }

        [Column("STATUS_REVIEW", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? StatusReview { get; set; }

        [Column("IMG", TypeName = "varbinary(max)")]
        public byte[]? Img { get; set; }

        [Column("FILNAME_I", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? FilNameI { get; set; }

        [Column("CHARACTER_I", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? CharacterI { get; set; }

        [Column("LAST_UPDATE_I", TypeName = "datetime2")]
        public DateTime? LastUpdateI { get; set; }

        [Column("MME_TYPE_I", TypeName = "varchar(255)")]
        [StringLength(255)]
        public string? MmeTypeI { get; set; }

        // Nuevos campos de traza:
        [Column("MG_USER", TypeName = "varchar(255)")]
        public string? MgUser { get; set; }

        [Column("MG_DATE", TypeName = "datetime2")]
        public DateTime? MgDate { get; set; }

        [Column("MG_COMMENTS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? MgComments { get; set; }

        [Column("SP_USER", TypeName = "varchar(255)")]
        public string? SpUser { get; set; }

        [Column("SP_DATE", TypeName = "datetime2")]
        public DateTime? SpDate { get; set; }

        [Column("SP_COMMENTS", TypeName = "nvarchar(500)")]
        [StringLength(500)]
        public string? SpComments { get; set; }

        [Timestamp]
        [Column("RowVersion")] // o cambia el nombre si prefieres otro
        public byte[]? RowVersion { get; set; }
    }
}
