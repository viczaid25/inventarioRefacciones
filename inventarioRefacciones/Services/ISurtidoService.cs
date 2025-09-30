using inventarioRefacciones.Models;

namespace inventarioRefacciones.Services
{
    public interface ISurtidoService
    {
        Task<Surtido> CrearAsync(string usuario, string? comentarios = null);
        Task<Surtido?> ObtenerAsync(int id);
        Task AgregarLineaAsync(int surtidoId, int itemId, int cantidad, string? comentarios = null);
        Task ActualizarLineaAsync(int detId, int nuevaCantidad);
        Task EliminarLineaAsync(int detId);
        Task FinalizarAsync(int surtidoId, string usuario); // descuenta inventario + kardex
    }
}
