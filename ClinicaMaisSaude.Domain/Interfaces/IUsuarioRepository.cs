using ClinicaMaisSaude.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.Domain.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> ObterPorIdAsync(Guid id);
        Task<string> ObterNomeUsuarioAsync(Guid id);

        /// <summary>
        /// A conta pode usar a API? Não pode se estiver bloqueada (tentativas de login ou banimento), se o
        /// paciente estiver desativado/excluído/banido ou se o profissional estiver inativo. Vale mesmo com
        /// um JWT ainda válido: o bloqueio no login sozinho deixaria a sessão aberta até o token vencer.
        /// </summary>
        Task<bool> ContaLiberadaAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    }
}
