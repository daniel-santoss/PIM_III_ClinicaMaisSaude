using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.DTOs.AgendamentoHistorico;

namespace ClinicaMaisSaude.Application.Interfaces
{
    /// <summary>Leitura da agenda: listagens, um agendamento, histórico e horários/dias livres.</summary>
    public interface IAgendaService
    {
        // Convenção do projeto: Buscar* garante que existe (senão 404); Obter* pode devolver nulo.
        Task<AgendamentoResponse> BuscarPorIdAsync(Guid id);
        Task<PagedResult<AgendamentoResponse>> ObterTodosPaginadoAsync(int page, int pageSize, Guid? profissionalId = null, Guid? pacienteId = null, string? buscaPaciente = null, string? dataConsulta = null, string? status = null, bool riscoAltoApenas = false, string ordem = "asc");
        Task<IEnumerable<AgendamentoHistoricoResponse>> ObterHistoricoAsync(Guid agendamentoId);
        /// <param name="profissionalId">Restringe aos horários de um profissional (a remarcação mantém o profissional).</param>
        Task<List<string>> ObterHorariosDisponiveisAsync(DateTime data, int tipoConsultaInt, int? especialidadeId = null, Guid? origemId = null, Guid? profissionalId = null);
        /// <summary>Dias do mês (yyyy-MM-dd), a partir de hoje, com pelo menos um horário livre.</summary>
        Task<List<string>> ObterDiasDisponiveisAsync(int ano, int mes, int tipoConsultaInt, int? especialidadeId = null, Guid? origemId = null, Guid? profissionalId = null);
    }
}
