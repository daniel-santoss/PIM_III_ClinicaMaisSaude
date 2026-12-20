using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.Application.Interfaces
{
    public interface ICadastroService
    {
        Task<CadastroResult> CadastrarAsync(CadastroRequest request);
        Task<IEnumerable<UsuarioResponse>> ListarUsuariosAsync();
        Task<CadastroResult> RedefinirSenhaAsync(Guid id, string novaSenha);
        /// <summary>Papel da conta de acesso, ou <c>null</c> se a conta não existe.</summary>
        Task<RoleUsuario?> ObterRoleAsync(Guid usuarioId);
        Task PurgeTestsAsync();
    }

    public class CadastroResult
    {
        public bool Sucesso { get; set; }
        public string Mensagem { get; set; } = string.Empty;
    }

    public class UsuarioResponse
    {
        public Guid Id { get; set; }
        // Anuláveis: a identidade vem da Pessoa, e o vínculo (PessoaId) ainda é opcional no modelo (backlog E1-08).
        public string? Nome { get; set; }
        public string? Email { get; set; }
        public string? Cpf { get; set; }
        public string TipoUsuario { get; set; } = string.Empty;
    }
}
