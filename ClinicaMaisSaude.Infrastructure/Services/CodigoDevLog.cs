using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ClinicaMaisSaude.Infrastructure.Services
{
    /// <summary>
    /// Atalho de DESENVOLVIMENTO: quando <c>Security:ExporCodigosDev</c> está ligado (só em
    /// appsettings.Development.json), loga no console da API o código de verificação gerado — para
    /// testar os fluxos (recuperação, primeiro acesso, verificação de e-mail) sem depender do e-mail.
    /// Em produção a flag fica ausente/false e NADA é logado; o código continua guardado apenas como
    /// HMAC. É um auxílio de dev, não um substituto do e-mail — nunca ligue isto fora de dev.
    /// </summary>
    public static class CodigoDevLog
    {
        /// <summary>A flag de desenvolvimento está ligada? (O Program.cs recusa ligá-la fora de Development.)</summary>
        public static bool Ligado(IConfiguration config) =>
            bool.TryParse(config[ConfigKeys.ExporCodigosDev], out var ligado) && ligado;

        /// <summary>Falha a inicialização se a flag estiver ligada fora de Development (ex.: variável de
        /// ambiente esquecida num servidor), para nenhum código ou e-mail ir parar no log.</summary>
        public static void ExigirSoEmDesenvolvimento(IConfiguration config, bool ehDesenvolvimento)
        {
            if (!ehDesenvolvimento && Ligado(config))
                throw new System.InvalidOperationException(
                    $"{ConfigKeys.ExporCodigosDev} só pode ser ligado em Development: ele grava códigos de verificação no log.");
        }

        public static void Emitir(IConfiguration config, ILogger logger, TipoVerificacao tipo, string email, string codigo, int expiracaoMin)
        {
            if (Ligado(config))
                logger.LogWarning("[DEV] Código {Tipo} para {Email}: {Codigo} (expira em {Min} min)", tipo, email, codigo, expiracaoMin);
        }
    }
}
