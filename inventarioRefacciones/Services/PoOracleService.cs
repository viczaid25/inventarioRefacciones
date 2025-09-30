using System.Collections.Generic;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using Dapper;
using inventarioRefacciones.Models.ViewModels;

namespace inventarioRefacciones.Services
{
    public class PoOracleService : IPoOracleService
    {
        private readonly string _connStr;
        public PoOracleService(string connStr) => _connStr = connStr;

        public async Task<List<PoLineaVm>> ObtenerLineasPorPoAsync(string numeroPo)
        {
            const string sql = @"
SELECT
    poh.segment1              AS num_oc,
    pol.line_num              AS line_num,
    pol.item_description      AS item_description,
    pll.quantity              AS cantidad_ordenada,
    NVL(SUM(rti.quantity),0)  AS cantidad_recibida,
    (pll.quantity - NVL(SUM(rti.quantity),0)) AS cantidad_pendiente,
    CASE
        WHEN NVL(SUM(rti.quantity),0) = 0 THEN 'No Recibida'
        WHEN NVL(SUM(rti.quantity),0) < pll.quantity THEN 'Parcialmente Recibida'
        WHEN NVL(SUM(rti.quantity),0) >= pll.quantity THEN 'Completamente Recibida'
    END AS estatus
FROM
    po_headers_all poh
    JOIN po_lines_all pol
      ON poh.po_header_id = pol.po_header_id
    JOIN po_line_locations_all pll
      ON pol.po_line_id = pll.po_line_id
    LEFT JOIN rcv_transactions rti
      ON pll.line_location_id = rti.po_line_location_id
     AND rti.transaction_type IN ('RECEIVE','DELIVER')
WHERE poh.segment1 = :numero_oc
GROUP BY
    poh.segment1,
    pol.line_num,
    pol.item_description,
    pll.quantity
ORDER BY pol.line_num";

            using var conn = new OracleConnection(_connStr);
            var filas = await conn.QueryAsync<PoLineaVm>(sql, new { numero_oc = numeroPo });
            return filas.AsList();
        }
    }
}
