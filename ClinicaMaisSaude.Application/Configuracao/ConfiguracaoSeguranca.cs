using System.ComponentModel.DataAnnotations;

namespace ClinicaMaisSaude.Application.Configuracao
{
    /// <summary>
    /// Seção "Security". O pepper é a chave do HMAC dos códigos de verificação por e-mail (recuperação de
    /// senha, primeiro acesso, verificação de e-mail). Validado na subida para a API não iniciar sem ele.
    /// Os services ainda o leem pelo IConfiguration (ConfigKeys.CodigoRecuperacaoPepper); migrar para esta
    /// classe fica para quando eles forem mexidos (docs/adr/0007).
    /// </summary>
    public sealed class ConfiguracaoSeguranca
    {
        public const string Secao = "Security";

        [Required(ErrorMessage = "Security:CodigoRecuperacaoPepper não configurado. Defina em user-secrets ou variável de ambiente.")]
        [MinLength(16, ErrorMessage = "Security:CodigoRecuperacaoPepper precisa ter pelo menos 16 caracteres.")]
        public string CodigoRecuperacaoPepper { get; set; } = string.Empty;

        /// <summary>Só em desenvolvimento: grava os códigos no log (ver CodigoDevLog).</summary>
        public bool ExporCodigosDev { get; set; }
    }
}
