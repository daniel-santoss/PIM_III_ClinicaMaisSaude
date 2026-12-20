using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using ClinicaMaisSaude.Application.Configuracao;
using Xunit;

namespace ClinicaMaisSaude.Application.Tests.Configuracao
{
    // As mesmas regras rodam na subida da API (ValidateDataAnnotations + ValidateOnStart).
    public class ConfiguracaoTests
    {
        private static List<ValidationResult> Validar(object configuracao)
        {
            var erros = new List<ValidationResult>();
            Validator.TryValidateObject(configuracao, new ValidationContext(configuracao), erros, validateAllProperties: true);
            return erros;
        }

        [Fact]
        public void Jwt_sem_segredo_e_recusado()
        {
            var erros = Validar(new ConfiguracaoJwt());

            Assert.Contains(erros, e => e.ErrorMessage!.Contains("JwtConfig:Secret"));
        }

        [Fact]
        public void Jwt_com_segredo_curto_e_recusado()
        {
            var erros = Validar(new ConfiguracaoJwt { Secret = "curto-demais" });

            Assert.Contains(erros, e => e.ErrorMessage!.Contains("32 caracteres"));
        }

        [Fact]
        public void Jwt_valido_usa_os_padroes_de_duracao()
        {
            var jwt = new ConfiguracaoJwt { Secret = new string('x', 32) };

            Assert.Empty(Validar(jwt));
            Assert.Equal(15, jwt.AccessTokenMinutos);
            Assert.Equal(7, jwt.RefreshTokenDias);
        }

        [Fact]
        public void Limite_de_agendamento_zerado_e_recusado()
        {
            Assert.NotEmpty(Validar(new ConfiguracaoAgendamento { MaxConsultasNoMesmoDia = 0 }));
            Assert.Empty(Validar(new ConfiguracaoAgendamento()));
        }

        [Fact]
        public void Seguranca_sem_pepper_e_recusada()
        {
            Assert.Contains(Validar(new ConfiguracaoSeguranca()), e => e.ErrorMessage!.Contains("CodigoRecuperacaoPepper"));
            Assert.Empty(Validar(new ConfiguracaoSeguranca { CodigoRecuperacaoPepper = new string('p', 16) }));
        }
    }
}
