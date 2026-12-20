using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;

namespace ClinicaMaisSaude.Application.Interfaces
{
    /// <summary>Agendar, editar e remarcar (ver também ICicloAgendamentoService e IAgendaService).</summary>
    public interface IAgendamentoService
    {
        Task<AgendamentoResponse> AdicionarAsync(AgendamentoRequest request, Guid usuarioLogadoId);
        Task<AgendamentoResponse> AtualizarAsync(Guid id, AgendamentoRequest request, Guid usuarioLogadoId);
        Task<AgendamentoResponse> RemarcarAsync(Guid id, RemarcarAgendamentoRequest request, Guid usuarioLogadoId);
    }
}
