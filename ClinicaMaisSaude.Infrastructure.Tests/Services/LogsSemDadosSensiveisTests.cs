using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Services
{
    // Sem SMTP configurado o e-mail não é enviado. O corpo (que pode ter código de verificação) só vai
    // para o log com a flag de desenvolvimento ligada, e essa flag não é aceita fora de Development.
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
        public async Task SemSmtp_ComFlagDeDev_LogaOCorpoParaTestarOFluxo()
        {
            var logger = new LoggerDeTeste<SmtpEmailService>();
            var servico = new SmtpEmailService(Config(exporCodigos: true), logger);

            await servico.EnviarAsync("maria@gmail.com", "Código de verificação", "<p>html</p>", Corpo);

            Assert.Contains("ABC234", string.Join("\n", logger.Mensagens));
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

        private sealed class LoggerDeTeste<T> : ILogger<T>
        {
            public List<string> Mensagens { get; } = new();
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => Mensagens.Add(formatter(state, exception));
        }
    }
}
