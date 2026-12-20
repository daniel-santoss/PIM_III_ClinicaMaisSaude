using ClinicaMaisSaude.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Linq;
using System.Reflection;

namespace ClinicaMaisSaude.API.Tests.Authorization
{
    /// <summary>
    /// A API exige login por padrão (FallbackPolicy no Program.cs). Este teste trava a lista das ações
    /// públicas: tornar uma rota anônima exige incluí-la aqui, o que deixa a decisão visível na revisão.
    /// </summary>
    public class RotasAnonimasTests
    {
        private static readonly string[] AnonimasPermitidas =
        {
            "AuthController.Login",
            "AuthController.RefreshToken",
            "AuthController.SolicitarRecuperacao",
            "AuthController.ValidarCodigo",
            "AuthController.RedefinirSenha",
            "AutoCadastroController.ObterDeclaracao",
            "AutoCadastroController.SolicitarVerificacaoEmail",
            "AutoCadastroController.ConfirmarVerificacaoEmail",
            "AutoCadastroController.Solicitar",
            "AutoCadastroController.SolicitarPrimeiroAcesso",
            "AutoCadastroController.ConfirmarPrimeiroAcesso",
            "AutoCadastroController.DefinirSenhaPrimeiroAcesso",
            "EspecialidadesController.ListarTodas",
            "EspecialidadesController.ListarDisponiveis",
        };

        private static string[] AcoesAnonimas() =>
            typeof(AuthController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
                    .Where(m => m.IsDefined(typeof(AllowAnonymousAttribute)) || t.IsDefined(typeof(AllowAnonymousAttribute), inherit: true))
                    .Select(m => $"{t.Name}.{m.Name}"))
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

        [Fact]
        public void So_as_rotas_publicas_aprovadas_sao_anonimas()
        {
            var esperadas = AnonimasPermitidas.OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(esperadas, AcoesAnonimas());
        }

        [Fact]
        public void Toda_rota_anonima_que_recebe_dados_tem_rate_limit()
        {
            // As rotas anônimas de escrita (login, códigos, cadastro, refresh) são alvo de força bruta.
            // Só as leituras públicas (lista de especialidades, formulário da declaração) ficam sem teto.
            var semLimite = typeof(AuthController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.IsDefined(typeof(AllowAnonymousAttribute)))
                    .Where(m => !m.IsDefined(typeof(HttpGetAttribute)))
                    .Where(m => !m.IsDefined(typeof(EnableRateLimitingAttribute)))
                    .Select(m => $"{t.Name}.{m.Name}"))
                .ToArray();

            Assert.Empty(semLimite);
        }

        [Fact]
        public void Nenhum_controller_inteiro_e_anonimo()
        {
            // [AllowAnonymous] na classe venceria até o [Authorize] de uma ação nova: marcar sempre por ação.
            var controllersAnonimos = typeof(AuthController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.IsDefined(typeof(AllowAnonymousAttribute), inherit: true))
                .Select(t => t.Name)
                .ToArray();
            Assert.Empty(controllersAnonimos);
        }
    }
}
