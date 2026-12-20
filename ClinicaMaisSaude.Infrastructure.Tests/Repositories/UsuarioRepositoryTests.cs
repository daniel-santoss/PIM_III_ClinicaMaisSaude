using System;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.Infrastructure.Repositories;
using ClinicaMaisSaude.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Repositories
{
    // ContaLiberadaAsync é a regra do ContaBloqueadaMiddleware: decide, a cada requisição autenticada,
    // se a conta ainda pode usar a API mesmo com um JWT válido.
    public class UsuarioRepositoryTests : IDisposable
    {
        private readonly ClinicaDbContext _context;
        private readonly UsuarioRepository _repositorio;

        public UsuarioRepositoryTests()
        {
            _context = new ClinicaDbContext(new DbContextOptionsBuilder<ClinicaDbContext>()
                .UseInMemoryDatabase($"usuarios-{Guid.NewGuid()}")
                .Options);
            _repositorio = new UsuarioRepository(_context);
        }

        private async Task<Guid> Cadastrar(string tipo)
        {
            await new CadastroService(_context).CadastrarAsync(new CadastroRequest
            {
                Nome = "Maria Souza",
                Email = tipo == PerfisUsuario.Paciente ? "maria@gmail.com" : "maria.souza@clinicamaissaude.com.br",
                Cpf = "390.533.447-05",
                Senha = "Senha#123",
                TipoUsuario = tipo,
                Crm = tipo == PerfisUsuario.Medico ? "123456" : null,
                UfCrm = tipo == PerfisUsuario.Medico ? "SP" : null,
            });
            return _context.Usuarios.Single().Id;
        }

        [Fact]
        public async Task PacienteAtivo_EstaLiberado()
        {
            var id = await Cadastrar(PerfisUsuario.Paciente);

            Assert.True(await _repositorio.ContaLiberadaAsync(id));
        }

        [Fact]
        public async Task ContaBloqueada_NaoEstaLiberada()
        {
            var id = await Cadastrar(PerfisUsuario.Paciente);
            _context.Usuarios.Single().BloquearPermanentemente();
            await _context.SaveChangesAsync();

            Assert.False(await _repositorio.ContaLiberadaAsync(id));
        }

        [Fact]
        public async Task PacienteDesativado_NaoEstaLiberado()
        {
            var id = await Cadastrar(PerfisUsuario.Paciente);
            _context.Pacientes.Single().Desativar();
            await _context.SaveChangesAsync();

            Assert.False(await _repositorio.ContaLiberadaAsync(id));
        }

        [Fact]
        public async Task ProfissionalAtivo_EstaLiberado()
        {
            var id = await Cadastrar(PerfisUsuario.Medico);

            Assert.True(await _repositorio.ContaLiberadaAsync(id));
        }

        [Fact]
        public async Task ProfissionalInativo_NaoEstaLiberado()
        {
            var id = await Cadastrar(PerfisUsuario.Medico);
            _context.Profissionais.Single().Desativar();
            await _context.SaveChangesAsync();

            Assert.False(await _repositorio.ContaLiberadaAsync(id));
        }

        public void Dispose() => _context.Dispose();
    }
}
