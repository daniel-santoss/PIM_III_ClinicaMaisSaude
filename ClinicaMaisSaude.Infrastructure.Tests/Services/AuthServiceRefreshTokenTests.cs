using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.Infrastructure.Services;
using ClinicaMaisSaude.Infrastructure.Tests.SqlServer;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Services
{
    // O refresh token vale 7 dias. O cliente recebe o token em claro e o banco guarda só o SHA-256:
    // quem ler o banco (ou um backup) não consegue reaproveitar a sessão de ninguém.
    // Roda em SQL Server real: o login apaga tokens antigos com ExecuteDelete, que o InMemory não suporta.
    public class AuthServiceRefreshTokenTests : IDisposable
    {
        private const string Senha = "Senha#123";
        private readonly BancoSqlServerTeste _banco;
        private readonly ClinicaDbContext _context;
        private readonly AuthService _service;

        public AuthServiceRefreshTokenTests()
        {
            _banco = new BancoSqlServerTeste();
            _context = _banco.Context;
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [ConfigKeys.JwtSecret] = "segredo-de-teste-com-pelo-menos-32-caracteres!",
                })
                .Build();
            _service = new AuthService(_context, config);
        }

        private async Task<LoginResponse> Logar()
        {
            await new CadastroService(_context).CadastrarAsync(new CadastroRequest
            {
                Nome = "Maria Souza",
                Email = "maria@gmail.com",
                Cpf = "390.533.447-05",
                Senha = Senha,
                TipoUsuario = PerfisUsuario.Paciente,
            });
            return await _service.AutenticarAsync(new LoginRequest { Identificador = "maria@gmail.com", Senha = Senha });
        }

        [FactSqlServer]
        public async Task Login_GravaSoOHashDoRefreshToken()
        {
            var login = await Logar();

            var gravado = _context.RefreshTokens.Single().Token;
            Assert.NotEqual(login.RefreshToken, gravado);
            Assert.Equal(CodigoVerificacaoCripto.HashTokenHex(login.RefreshToken), gravado);
            Assert.Equal(64, login.RefreshToken.Length); // 256 bits em hex
        }

        [FactSqlServer]
        public async Task Refresh_ComOTokenEmClaro_RenovaASessao()
        {
            var login = await Logar();

            var renovado = await _service.RefreshTokenAsync(new RefreshTokenRequest { Token = login.Token, RefreshToken = login.RefreshToken });

            Assert.False(string.IsNullOrEmpty(renovado.Token));
            Assert.NotEqual(login.RefreshToken, renovado.RefreshToken);
        }

        [FactSqlServer]
        public async Task Refresh_ComOValorDoBanco_EhRecusado()
        {
            // Quem copiou a coluna do banco tem só o hash, que não serve como refresh token.
            await Logar();
            var hashDoBanco = _context.RefreshTokens.Single().Token;

            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                _service.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = hashDoBanco }));
        }

        [FactSqlServer]
        public async Task Refresh_ReusarOMesmoToken_EhRecusado()
        {
            var login = await Logar();
            await _service.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = login.RefreshToken });

            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                _service.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = login.RefreshToken }));
        }

        public void Dispose() => _banco.Dispose();
    }
}
