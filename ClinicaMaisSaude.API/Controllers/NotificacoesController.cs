using ClinicaMaisSaude.Application.DTOs;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificacoesController : ClinicaControllerBase
    {
        private readonly INotificacaoService _notificacaoService;

        public NotificacoesController(INotificacaoService notificacaoService)
        {
            _notificacaoService = notificacaoService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<NotificacaoResponse>>> ObterTodas()
        {
            var notificacoes = await _notificacaoService.ObterNotificacoesAsync(UsuarioLogadoId);
            return Ok(notificacoes);
        }

        [HttpPatch("{id}/lida")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> MarcarComoLida(Guid id)
        {
            await _notificacaoService.MarcarComoLidaAsync(id, UsuarioLogadoId);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Remover(Guid id)
        {
            await _notificacaoService.RemoverAsync(id, UsuarioLogadoId);
            return NoContent();
        }
    }
}
