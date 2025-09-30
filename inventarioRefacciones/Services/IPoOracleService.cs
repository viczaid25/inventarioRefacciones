using System.Collections.Generic;
using System.Threading.Tasks;
using inventarioRefacciones.Models.ViewModels;

namespace inventarioRefacciones.Services
{
    public interface IPoOracleService
    {
        Task<List<PoLineaVm>> ObtenerLineasPorPoAsync(string numeroPo);
    }
}
