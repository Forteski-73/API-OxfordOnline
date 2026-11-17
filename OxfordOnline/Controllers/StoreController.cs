using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OxfordOnline.Resources;
using OxfordOnline.Services;

namespace OxfordOnline.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("v{version:apiVersion}/[controller]")]
    public class StoreController : ControllerBase
    {
        private readonly BreakageService _breakageService;
        private readonly ILogger<StoreController> _logger;

        public StoreController(BreakageService breakageService, ILogger<StoreController> logger)
        {
            _breakageService = breakageService;
            _logger = logger;
        }

        /// <summary>
        /// GET: v1/Store
        /// Lojas ativas que o usuário enxerga no módulo de quebras: [{ storeId, name }].
        /// </summary>
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetStores()
        {
            try
            {
                return Ok(await _breakageService.GetStoresAsync());
            }
            catch (BreakageException ex)
            {
                return StatusCode(ex.StatusCode, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, EndPointsMessages.ErrorGettingStores);
                return StatusCode(500, new
                {
                    message = EndPointsMessages.ErrorGettingStores,
                    error = ex.InnerException?.Message ?? ex.Message
                });
            }
        }
    }
}
