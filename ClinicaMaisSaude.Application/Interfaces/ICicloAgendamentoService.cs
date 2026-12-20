using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;

namespace ClinicaMaisSaude.Application.Interfaces
{
    /// <summary>Ciclo de vida de um agendamento já criado: status, cancelamento lógico e exames.</summary>
    public interface ICicloAgendamentoService
    {
        Task<AgendamentoResponse> AlterarStatusAsync(Guid id, int novoStatusInt, Guid usuarioLogadoId);
        Task DeletarAsync(Guid id, Guid usuarioLogadoId);
        Task ConcluirExameAsync(Guid id, bool exigeResultadoPosterior, Guid usuarioLogadoId);
        Task MarcarResultadoDisponivelAsync(Guid id);
        Task MarcarResultadoRetiradoAsync(Guid id);
    }
}
