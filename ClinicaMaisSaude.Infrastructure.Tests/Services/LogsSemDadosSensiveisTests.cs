using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Services
{
    // Sem SMTP configurado o e-mail não é enviado e só o assunto vai para o log: nunca o destinatário nem o
    // corpo (que pode ter código de verificação). A flag de desenvolvimento não é aceita fora de Development.
    public class LogsSemDadosSensiveisTests
    {
        private const string Corpo = "Seu código é ABC234";

        private static IConfiguration Config(bool exporCodigos) =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [ConfigKeys.ExporCodigosDev] = exporCodigos ? "true" : null,
                })
                .Build();

        [Fact]
        public async Task SemSmtp_ESemFlag_NaoLogaCorpoNemDestinatario()
        {
            var logger = new LoggerDeTeste<SmtpEmailService>();
            var servico = new SmtpEmailService(Config(exporCodigos: false), logger);

            await servico.EnviarAsync("maria@gmail.com", "Código de verificação", "<p>html</p>", Corpo);

            var log = string.Join("\n", logger.Mensagens);
            Assert.Contains("Código de verificação", log);
            Assert.DoesNotContain("ABC234", log);
            Assert.DoesNotContain("maria@gmail.com", log);
        }

        [Fact]
        public async Task SemSmtp_MesmoComFlagDeDev_NaoLogaCorpoNemDestinatario()
        {
            // Em desenvolvimento o código aparece pelo CodigoDevLog; o e-mail em si nunca vai para o log.
            var logger = new LoggerDeTeste<SmtpEmailService>();
            var servico = new SmtpEmailService(Config(exporCodigos: true), logger);

            await servico.EnviarAsync("maria@gmail.com", "Código de verificação", "<p>html</p>", Corpo);

            var log = string.Join("\n", logger.Mensagens);
            Assert.DoesNotContain("ABC234", log);
            Assert.DoesNotContain("maria@gmail.com", log);
        }

        [Fact]
        public async Task SemSmtp_AssuntoComQuebraDeLinha_NaoCriaLinhaFalsaNoLog()
        {
            var logger = new LoggerDeTeste<SmtpEmailService>();
            var servico = new SmtpEmailService(Config(exporCodigos: false), logger);

            await servico.EnviarAsync("maria@gmail.com", "Aviso\r\n[ERRO] linha forjada", "<p>html</p>");

            Assert.DoesNotContain("\n", Assert.Single(logger.Mensagens));
        }

        [Fact]
        public async Task FalhaNoAvisoDeTrocaDeEmail_LogaOMotivo_SemOsEnderecos()
        {
            // A resposta do servidor de e-mail costuma citar o endereço, então a exceção também não vai para o log.
            var logger = new LoggerDeTeste<AvisoContaService>();
            var servico = new AvisoContaService(new EmailRecusado(), Config(exporCodigos: false), logger);

            await servico.AvisarTrocaDeEmailAsync("Maria Souza", "maria@gmail.com", "maria.souza@gmail.com");

            Assert.Equal(2, logger.Mensagens.Count);
            Assert.Contains("antigo", logger.Mensagens[0]);
            Assert.Contains("novo", logger.Mensagens[1]);
            Assert.All(logger.Mensagens, m => Assert.Contains(nameof(SmtpStatusCode.MailboxUnavailable), m));
            Assert.DoesNotContain("@gmail.com", string.Join("\n", logger.Mensagens));
        }

        [Fact]
        public async Task CriacaoDoAdministrador_NaoLogaOEmail()
        {
            var logger = new LoggerDeTeste<LogsSemDadosSensiveisTests>();
            using var context = new ClinicaDbContext(new DbContextOptionsBuilder<ClinicaDbContext>()
                .UseInMemoryDatabase($"admin-{Guid.NewGuid()}")
                .Options);

            await AdminSeeder.SeedAdminAsync(context, Config(exporCodigos: false), isDevelopment: true, logger);

            var log = string.Join("\n", logger.Mensagens);
            Assert.Contains("Administrador inicial criado", log);
            Assert.DoesNotContain("@", log);
        }

        [Fact]
        public void FlagDeDev_ForaDeDevelopment_ImpedeAInicializacao()
        {
            Assert.Throws<InvalidOperationException>(() =>
                CodigoDevLog.ExigirSoEmDesenvolvimento(Config(exporCodigos: true), ehDesenvolvimento: false));
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void Demais_Combinacoes_SaoAceitas(bool exporCodigos, bool ehDesenvolvimento)
        {
            CodigoDevLog.ExigirSoEmDesenvolvimento(Config(exporCodigos), ehDesenvolvimento);
        }

        private sealed class EmailRecusado : IEmailService
        {
            public Task EnviarAsync(string destinatario, string assunto, string corpoHtml, string? corpoTexto = null) =>
                throw new SmtpException(SmtpStatusCode.MailboxUnavailable, $"550 5.1.1 <{destinatario}> user unknown");
        }

        private sealed class LoggerDeTeste<T> : ILogger<T>
        {
            public List<string> Mensagens { get; } = new();
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => Mensagens.Add(formatter(state, exception) + exception);
        }
    }
}
