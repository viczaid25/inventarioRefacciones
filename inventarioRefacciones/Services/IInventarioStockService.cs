using System.Threading.Tasks;

namespace inventarioRefacciones.Services
{
    public interface IInventarioStockService
    {
        Task AgregarExistenciasAsync(int itemId, int cantidad, string? referencia, string? comentarios, string usuario);
    }
}
