using System;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;

namespace ClinicaMaisSaude.Domain.Tests.Entities
{
    // Invariantes de situação do paciente (Situacao). O login passou a bloquear
    // pacientes não-ativos (desativado/excluído/banido), então estes contratos
    // sustentam essa regra de segurança.
    public class PacienteTests
    {
        // Identidade (Nome/Cpf/Telefone/Email) vive na Pessoa; o Paciente só aponta para ela e para a conta.
        private static Paciente NovoPaciente() => new(NovaConta(Guid.NewGuid()));

        private static Usuario NovaConta(Guid pessoaId) => new(pessoaId, "hash", RoleUsuario.Paciente);

        [Fact]
        public void Paciente_HerdaAPessoaDaConta()
        {
            var conta = NovaConta(Guid.NewGuid());

            var paciente = new Paciente(conta);

            Assert.Equal(conta.Id, paciente.UsuarioId);
            Assert.Equal(conta.PessoaId, paciente.PessoaId);
        }

        [Fact]
        public void AtivarComConta_DeOutraPessoa_EhRecusado()
        {
            var proponente = Paciente.NovoProponente(Guid.NewGuid());

            Assert.Throws<InvalidOperationException>(() => proponente.AtivarComConta(NovaConta(Guid.NewGuid())));
            Assert.Null(proponente.UsuarioId);
            Assert.True(proponente.EmAnalise);

            proponente.AtivarComConta(NovaConta(proponente.PessoaId));
            Assert.True(proponente.EstaAtivo);
        }

        [Fact]
        public void Paciente_NasceAtivo()
        {
            var paciente = NovoPaciente();
            Assert.Equal(Situacao.Ativo, paciente.Situacao);
            Assert.True(paciente.EstaAtivo);
        }

        [Fact]
        public void Desativar_TornaContaDesativada()
        {
            var paciente = NovoPaciente();

            paciente.Desativar();

            Assert.Equal(Situacao.Inativo, paciente.Situacao);
            Assert.False(paciente.EstaAtivo);
        }

        [Fact]
        public void Excluir_TornaContaExcluida()
        {
            var paciente = NovoPaciente();

            paciente.Excluir();

            Assert.Equal(Situacao.Excluido, paciente.Situacao);
            Assert.False(paciente.EstaAtivo);
        }

        [Fact]
        public void Banir_TornaContaBanida()
        {
            var paciente = NovoPaciente();

            paciente.Banir();

            Assert.Equal(Situacao.Banido, paciente.Situacao);
            Assert.False(paciente.EstaAtivo);
        }

        [Fact]
        public void Reativar_VoltaParaAtivo()
        {
            var paciente = NovoPaciente();
            paciente.Banir();

            paciente.Reativar();

            Assert.Equal(Situacao.Ativo, paciente.Situacao);
            Assert.True(paciente.EstaAtivo);
        }

        [Fact]
        public void AtualizarDados_NaoReativaContaEncerrada()
        {
            var paciente = NovoPaciente();
            paciente.Excluir();

            // Editar o perfil não deve "ressuscitar" uma conta encerrada.
            paciente.Atualizar(true);

            Assert.False(paciente.EstaAtivo);
        }
    }
}
