using ClinicaMaisSaude.Application.DTOs.Profissional;

namespace ClinicaMaisSaude.Application.Interfaces
{
    public interface IProfissionalService
    {
        Task<ProfissionalResponse?> ObterPorIdAsync(Guid id);
        Task<ProfissionalAtualizadoResponse> AtualizarAsync(Guid id, ProfissionalUpdateRequest request);
        Task DesativarAsync(Guid id, Guid usuarioLogadoId);
    }
}
