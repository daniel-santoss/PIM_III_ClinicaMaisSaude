using ClinicaMaisSaude.Application.DTOs.Especialidade;

namespace ClinicaMaisSaude.Application.Interfaces
{
    public interface IEspecialidadeService
    {
        List<EspecialidadeResponse> ListarTodas();
        Task<List<int>> ListarDisponiveisAsync();
        Task<List<EspecialidadeResponse>?> ObterMinhasAsync(Guid profissionalId);
        Task<List<EspecialidadeResponse>?> AtualizarMinhasAsync(Guid profissionalId, List<int> especialidadeIds);
    }
}
