using System.ComponentModel.DataAnnotations;
using ClinicaMaisSaude.Domain.Constants;

namespace ClinicaMaisSaude.Application.Configuracao
{
    /// <summary>
    /// Seção "JwtConfig". Validada na subida da API (ValidateOnStart): sem o segredo, ou com um segredo
    /// curto, a API nem inicia, em vez de falhar só no primeiro login.
    /// </summary>
    public sealed class ConfiguracaoJwt
    {
        public const string Secao = "JwtConfig";

        // HMAC-SHA256 pede uma chave de pelo menos 256 bits (32 bytes).
        [Required(ErrorMessage = "JwtConfig:Secret não configurado. Defina em user-secrets ou variável de ambiente.")]
        [MinLength(32, ErrorMessage = "JwtConfig:Secret precisa ter pelo menos 32 caracteres.")]
        public string Secret { get; set; } = string.Empty;

        [Required]
        public string Issuer { get; set; } = ConfigKeys.JwtIssuerPadrao;

        [Required]
        public string Audience { get; set; } = ConfigKeys.JwtAudiencePadrao;

        [Range(1, 1440, ErrorMessage = "JwtConfig:AccessTokenMinutos deve ficar entre 1 e 1440.")]
        public int AccessTokenMinutos { get; set; } = ConfigKeys.JwtAccessTokenMinutosPadrao;

        [Range(1, 90, ErrorMessage = "JwtConfig:RefreshTokenDias deve ficar entre 1 e 90.")]
        public int RefreshTokenDias { get; set; } = ConfigKeys.JwtRefreshTokenDiasPadrao;
    }
}
