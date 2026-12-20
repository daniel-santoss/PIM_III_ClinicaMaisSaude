using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.DTOs.Dashboard;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicaMaisSaude.API.Controllers
{
    [Authorize(Roles = PerfisUsuario.Medico + "," + PerfisUsuario.Enfermeira + "," + PerfisUsuario.Admin)]
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ClinicaControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        private (bool isAdmin, Guid? profissionalId) ObterContextoUsuario()
            => (IsAdmin, IsAdmin ? null : ProfissionalIdToken);

        [HttpGet("estatisticas")]
        public async Task<ActionResult<DashboardEstatisticasDto>> ObterEstatisticas(
            [FromQuery] DateTime dataInicio,
            [FromQuery] DateTime dataFim,
            [FromQuery] Guid? profissionalId = null,
            [FromQuery] string[]? status = null,
            [FromQuery] string[]? especialidades = null,
            CancellationToken cancellationToken = default)
        {
            var (isAdmin, profIdToken) = ObterContextoUsuario();
            var filtroProf = isAdmin ? profissionalId : profIdToken;

            var dto = await _dashboardService.ObterEstatisticasAsync(dataInicio, dataFim, filtroProf, isAdmin, status, especialidades, cancellationToken);

            return Ok(dto);
        }

        [HttpGet("profissional/{id}/detalhes")]
        public async Task<ActionResult<DetalhesProfissionalDto>> ObterDetalhesProfissional(
            Guid id,
            [FromQuery] DateTime dataInicio,
            [FromQuery] DateTime dataFim,
            CancellationToken cancellationToken = default)
        {
            var (isAdmin, profIdToken) = ObterContextoUsuario();
            if (!isAdmin && profIdToken != id)
            {
                throw new ForbiddenException("Você só pode ver os seus próprios dados.");
            }

            var dto = await _dashboardService.ObterDetalhesProfissionalAsync(id, dataInicio, dataFim, cancellationToken);
            return Ok(dto);
        }

        // ── EXCEL ───────────────────────────────────────────────────────────
        [HttpGet("exportar/excel")]
        [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
        public async Task<IActionResult> ExportarExcel([FromQuery] DateTime dataInicio, [FromQuery] DateTime dataFim, [FromQuery] string[]? status = null, [FromQuery] string[]? especialidades = null, CancellationToken cancellationToken = default)
        {
            var (isAdmin, profIdToken) = ObterContextoUsuario();
            var filtroProf = isAdmin ? (Guid?)null : profIdToken;

            var bytes = await _dashboardService.GerarExcelAsync(dataInicio, dataFim, status, especialidades, filtroProf, isAdmin, cancellationToken);
            var nomeArquivo = $"relatorio_{dataInicio:yyyyMMdd}_{dataFim:yyyyMMdd}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nomeArquivo);
        }

        // ── PDF ─────────────────────────────────────────────────────────────
        [HttpGet("exportar/pdf")]
        [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/pdf")]
        public async Task<IActionResult> ExportarPdf([FromQuery] DateTime dataInicio, [FromQuery] DateTime dataFim, [FromQuery] string[]? status = null, [FromQuery] string[]? especialidades = null, CancellationToken cancellationToken = default)
        {
            var (isAdmin, profIdToken) = ObterContextoUsuario();
            var filtroProf = isAdmin ? (Guid?)null : profIdToken;

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? userId = Guid.TryParse(userIdStr, out var parsed) ? parsed : null;
            var role = User.FindFirstValue(ClaimTypes.Role) ?? "Usuário";

            var bytes = await _dashboardService.GerarPdfAsync(dataInicio, dataFim, status, especialidades, filtroProf, isAdmin, userId, role, cancellationToken);
            var nomeArquivo = $"relatorio_{dataInicio:yyyyMMdd}_{dataFim:yyyyMMdd}.pdf";
            return File(bytes, "application/pdf", nomeArquivo);
        }
    }
}
