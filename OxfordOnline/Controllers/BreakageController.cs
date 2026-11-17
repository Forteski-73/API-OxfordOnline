using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OxfordOnline.Models.Dto;
using OxfordOnline.Resources;
using OxfordOnline.Services;

namespace OxfordOnline.Controllers
{
    /// <summary>
    /// Registros de quebra. Perfis, lojas e fluxo de status são validados em BreakageService;
    /// o usuário das ações vem sempre do token.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("v{version:apiVersion}/[controller]")]
    public class BreakageController : ControllerBase
    {
        private readonly BreakageService _breakageService;
        private readonly ILogger<BreakageController> _logger;

        public BreakageController(BreakageService breakageService, ILogger<BreakageController> logger)
        {
            _breakageService = breakageService;
            _logger = logger;
        }

        /// <summary>
        /// GET: v1/Breakage?status=&amp;storeId=&amp;dateFrom=&amp;dateTo=
        /// Lista filtrada, restrita às lojas do usuário, do mais recente para o mais antigo.
        /// status aceita lista separada por vírgula; datas yyyy-MM-dd inclusivas (created_at).
        /// Sem status, EXCLUIDO não é retornado. Perfis: GERENTE_LOJA (suas lojas) e CONTROLES_INT (todas).
        /// </summary>
        [Authorize]
        [HttpGet]
        public Task<IActionResult> GetBreakages(
            [FromQuery] string? status,
            [FromQuery] string? storeId,
            [FromQuery] string? dateFrom,
            [FromQuery] string? dateTo) =>
            HandleAsync(async () => Ok(await _breakageService.SearchAsync(status, storeId, dateFrom, dateTo)),
                EndPointsMessages.ErrorGettingBreakages);

        /// <summary>
        /// GET: v1/Breakage/{breakageId}/history
        /// Linha do tempo do registro em ordem cronológica (mais antigo primeiro).
        /// Perfis: GERENTE_LOJA (suas lojas) e CONTROLES_INT. Funciona também para EXCLUIDO.
        /// </summary>
        [Authorize]
        [HttpGet("{breakageId}/history")]
        public Task<IActionResult> GetHistory(uint breakageId) =>
            HandleAsync(async () => Ok(await _breakageService.GetHistoryAsync(breakageId)),
                EndPointsMessages.ErrorGettingBreakages);

        /// <summary>
        /// POST: v1/Breakage
        /// Cria um registro (breakageId deve ser 0) com status PENDENTE_GERENTE. ESTOQUISTA ou GERENTE_LOJA,
        /// em loja de user_store.
        /// </summary>
        [Authorize]
        [HttpPost]
        public Task<IActionResult> CreateBreakage([FromBody] BreakageCreateRequest request) =>
            HandleAsync(async () => StatusCode(StatusCodes.Status201Created, await _breakageService.CreateAsync(request)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/{breakageId}/edit
        /// Edita quantity e/ou photoUrl (PENDENTE_GERENTE ou DEVOLVIDO), com justificativa. Só GERENTE_LOJA.
        /// </summary>
        [Authorize]
        [HttpPost("{breakageId}/edit")]
        public Task<IActionResult> EditBreakage(uint breakageId, [FromBody] BreakageEditRequest request) =>
            HandleAsync(async () => Ok(await _breakageService.EditAsync(breakageId, request)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/{breakageId}/approve
        /// Aprova a etapa da fila do usuário, decidida pelo status atual:
        /// PENDENTE_GERENTE → PENDENTE_CI (GERENTE_LOJA) ou PENDENTE_CI → APROVADO (CONTROLES_INT).
        /// Status fora da fila do usuário → 409.
        /// </summary>
        [Authorize]
        [HttpPost("{breakageId}/approve")]
        public Task<IActionResult> ApproveBreakage(uint breakageId) =>
            HandleAsync(async () => Ok(await _breakageService.ApproveAsync(breakageId)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/{breakageId}/return
        /// Reprovar: PENDENTE_CI → DEVOLVIDO (CONTROLES_INT). reason obrigatório (mínimo 10 caracteres).
        /// Pode se repetir em ciclos (returnCount).
        /// </summary>
        [Authorize]
        [HttpPost("{breakageId}/return")]
        public Task<IActionResult> ReturnBreakage(uint breakageId, [FromBody] BreakageReasonRequest request) =>
            HandleAsync(async () => Ok(await _breakageService.ReturnAsync(breakageId, request)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/{breakageId}/resubmit
        /// Reenviar ao CI após reprovação: DEVOLVIDO → PENDENTE_CI (GERENTE_LOJA). reason opcional.
        /// </summary>
        [Authorize]
        [HttpPost("{breakageId}/resubmit")]
        public Task<IActionResult> ResubmitBreakage(uint breakageId, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] BreakageReasonRequest? request) =>
            HandleAsync(async () => Ok(await _breakageService.ResubmitAsync(breakageId, request)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/writeoff
        /// Baixa em lote (APROVADO → BAIXADO), só CONTROLES_INT. Cada id é independente;
        /// retorna 200 mesmo com falhas parciais.
        /// </summary>
        [Authorize]
        [HttpPost("writeoff")]
        public Task<IActionResult> WriteOffBreakages([FromBody] BreakageWriteOffRequest request) =>
            HandleAsync(async () => Ok(await _breakageService.WriteOffAsync(request)),
                EndPointsMessages.LogErrorSavingBreakage);

        /// <summary>
        /// POST: v1/Breakage/{breakageId}/delete
        /// Exclusão lógica (PENDENTE_GERENTE ou DEVOLVIDO → EXCLUIDO), só GERENTE_LOJA. reason obrigatório.
        /// O registro e o histórico permanecem no banco.
        /// </summary>
        [Authorize]
        [HttpPost("{breakageId}/delete")]
        public Task<IActionResult> DeleteBreakage(uint breakageId, [FromBody] BreakageReasonRequest request) =>
            HandleAsync(async () => Ok(await _breakageService.DeleteAsync(breakageId, request)),
                EndPointsMessages.LogErrorSavingBreakage);

        // Erros de negócio viram { message } com o código definido no serviço; o resto é 500.
        private async Task<IActionResult> HandleAsync(Func<Task<IActionResult>> action, string errorMessage)
        {
            try
            {
                return await action();
            }
            catch (BreakageException ex)
            {
                return StatusCode(ex.StatusCode, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                // O detalhe (SQL, tabelas) fica só no log; o cliente recebe a mensagem genérica.
                _logger.LogError(ex, errorMessage);
                return StatusCode(500, new { message = errorMessage });
            }
        }
    }
}
