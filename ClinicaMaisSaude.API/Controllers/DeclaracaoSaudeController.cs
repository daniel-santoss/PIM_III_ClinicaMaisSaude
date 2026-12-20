using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Application.DTOs.AutoCadastro;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Controllers
{
    /// <summary>
    /// Editor (admin) dos modelos de Declaração de Saúde e suas perguntas (Thread D — D5). Só admin.
    /// A leitura pública do modelo vigente (para o formulário) fica no AutoCadastroController.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DeclaracaoSaudeController : ClinicaControllerBase
    {
        private readonly IModeloDeclaracaoService _service;

        public DeclaracaoSaudeController(IModeloDeclaracaoService service)
        {
            _service = service;
        }

        [HttpGet("modelos")]
        public async Task<ActionResult<List<ModeloResumoResponse>>> ListarModelos()
        {
            ExigirAdmin();
            return Ok(await _service.ListarModelosAsync());
        }

        [HttpGet("modelos/{id}")]
        public async Task<ActionResult<ModeloDetalheResponse>> ObterModelo(Guid id)
        {
            ExigirAdmin();
            var modelo = await _service.ObterModeloAsync(id);
            if (modelo == null) throw new NotFoundException("Modelo não encontrado.");
            return Ok(modelo);
        }

        [HttpPost("modelos")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<ActionResult<ModeloDetalheResponse>> CriarModelo([FromBody] CriarModeloRequest request)
        {
            ExigirAdmin();
            var criado = await _service.CriarModeloAsync(request);
            return Created("", criado);
        }

        [HttpPut("modelos/{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RenomearModelo(Guid id, [FromBody] RenomearModeloRequest request)
        {
            ExigirAdmin();
            await _service.RenomearModeloAsync(id, request?.Nome ?? string.Empty);
            return NoContent();
        }

        [HttpPost("modelos/{id}/definir-padrao")]
        public async Task<ActionResult<MensagemResponse>> DefinirPadrao(Guid id)
        {
            ExigirAdmin();
            await _service.DefinirModeloPadraoAsync(id);
            return Ok(new MensagemResponse { Mensagem = "Modelo definido como vigente." });
        }

        [HttpDelete("modelos/{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ExcluirModelo(Guid id)
        {
            ExigirAdmin();
            await _service.ExcluirModeloAsync(id);
            return NoContent();
        }

        [HttpPost("modelos/{id}/perguntas")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<ActionResult<PerguntaAdminResponse>> AdicionarPergunta(Guid id, [FromBody] PerguntaRequest request)
        {
            ExigirAdmin();
            var criada = await _service.AdicionarPerguntaAsync(id, request);
            return Created("", criada);
        }

        [HttpPost("modelos/{id}/perguntas/lote")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<ActionResult<List<PerguntaAdminResponse>>> AdicionarPerguntasEmLote(Guid id, [FromBody] PerguntasLoteRequest request)
        {
            ExigirAdmin();
            var criadas = await _service.AdicionarPerguntasEmLoteAsync(id, request?.Perguntas ?? new List<string>());
            return Created("", criadas);
        }

        [HttpPut("perguntas/{perguntaId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> EditarPergunta(Guid perguntaId, [FromBody] PerguntaRequest request)
        {
            ExigirAdmin();
            await _service.EditarPerguntaAsync(perguntaId, request);
            return NoContent();
        }

        [HttpDelete("perguntas/{perguntaId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ExcluirPergunta(Guid perguntaId)
        {
            ExigirAdmin();
            await _service.ExcluirPerguntaAsync(perguntaId);
            return NoContent();
        }

        [HttpPut("modelos/{id}/perguntas/ordem")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Reordenar(Guid id, [FromBody] List<Guid> perguntaIdsNaOrdem)
        {
            ExigirAdmin();
            await _service.ReordenarPerguntasAsync(id, perguntaIdsNaOrdem);
            return NoContent();
        }

        private void ExigirAdmin()
        {
            if (!IsAdmin)
                throw new ForbiddenException("Apenas administradores podem gerenciar a Declaração de Saúde.");
        }
    }
}
