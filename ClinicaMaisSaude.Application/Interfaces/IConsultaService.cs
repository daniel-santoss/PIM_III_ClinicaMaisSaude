using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Consulta;

namespace ClinicaMaisSaude.Application.Interfaces
{
    public interface IConsultaService
    {
        Task<SugestaoTriagemResponse> SugerirTipoAsync(string sintomas, Guid? pacienteId, string? tipoUsuario, bool isAdmin, Guid usuarioLogadoId);
        Task RemoverPenalidadeAsync(Guid pacienteId);
        Task<List<ViolacaoIaResponse>> ObterViolacoesAsync();
        Task<List<ViolacaoIaResumoResponse>> ObterViolacoesDebugAsync();
    }
}
