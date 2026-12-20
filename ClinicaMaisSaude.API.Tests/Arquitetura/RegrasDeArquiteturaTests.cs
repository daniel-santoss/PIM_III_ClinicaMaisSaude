using System;
using System.Linq;
using Assembly = System.Reflection.Assembly;
using Architecture = ArchUnitNET.Domain.Architecture;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Infrastructure.Data;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ClinicaMaisSaude.API.Tests.Arquitetura
{
    /// <summary>
    /// Regras da Clean Architecture verificadas a cada build (ver docs/adr/0005).
    /// Se um teste daqui falhar, a mudança quebrou uma fronteira entre camadas: corrija o código, não o teste.
    /// </summary>
    public class RegrasDeArquiteturaTests
    {
        private static readonly Assembly Domain = typeof(Agendamento).Assembly;
        private static readonly Assembly Application = typeof(IAgendamentoService).Assembly;
        private static readonly Assembly Infrastructure = typeof(ClinicaDbContext).Assembly;
        private static readonly Assembly Api = typeof(Program).Assembly;

        private static readonly Architecture Sistema =
            new ArchLoader().LoadAssemblies(Domain, Application, Infrastructure, Api).Build();

        // ---------- Direção das dependências entre projetos ----------
        // O compilador só grava a referência a um assembly que o código realmente usa, então
        // conferir as referências do assembly compilado é exato.

        private static string[] Referencias(Assembly assembly) =>
            assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        [Theory]
        [InlineData("ClinicaMaisSaude.Application")]
        [InlineData("ClinicaMaisSaude.Infrastructure")]
        [InlineData("ClinicaMaisSaude.API")]
        [InlineData("Microsoft.EntityFrameworkCore")]
        [InlineData("Microsoft.AspNetCore")]
        public void Domain_nao_depende_de_outras_camadas_nem_de_frameworks(string proibido)
        {
            Assert.DoesNotContain(Referencias(Domain), r => r.StartsWith(proibido, StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("ClinicaMaisSaude.Infrastructure")]
        [InlineData("ClinicaMaisSaude.API")]
        [InlineData("Microsoft.EntityFrameworkCore")]
        [InlineData("Microsoft.AspNetCore")]
        public void Application_nao_depende_de_infraestrutura_nem_da_api(string proibido)
        {
            Assert.DoesNotContain(Referencias(Application), r => r.StartsWith(proibido, StringComparison.Ordinal));
        }

        [Fact]
        public void Infrastructure_nao_depende_da_api()
        {
            Assert.DoesNotContain(Referencias(Infrastructure), r => r.StartsWith("ClinicaMaisSaude.API", StringComparison.Ordinal));
        }

        // ---------- Controllers ----------

        [Fact]
        public void Controllers_nao_acessam_o_banco_diretamente()
        {
            Classes().That().ResideInNamespace("ClinicaMaisSaude.API.Controllers")
                .Should().NotDependOnAny(Classes().That().AreAssignableTo(typeof(ClinicaDbContext)))
                .Check(Sistema);
        }

        // ---------- Quem usa o ClinicaDbContext (dívida congelada) ----------
        // O caminho previsto é service da Application → repositório/UnitOfWork da Infrastructure.
        // Os services abaixo nasceram usando o DbContext direto. Eles ficam permitidos, mas a lista
        // só pode DIMINUIR: um service novo deve usar repositório. Ao migrar um deles, tire-o daqui.
        private static readonly string[] UsamDbContextPermitidos =
        {
            // Infraestrutura de dados: é o lugar certo.
            "ClinicaMaisSaude.Infrastructure.Data.",
            "ClinicaMaisSaude.Infrastructure.Repositories.",
            "ClinicaMaisSaude.Infrastructure.Migrations.",
            // Dívida: services com regra de negócio usando o DbContext direto.
            "ClinicaMaisSaude.Infrastructure.Services.AuthService",
            "ClinicaMaisSaude.Infrastructure.Services.AutoCadastroService",
            "ClinicaMaisSaude.Infrastructure.Services.CadastroService",
            "ClinicaMaisSaude.Infrastructure.Services.ConsultaService",
            "ClinicaMaisSaude.Infrastructure.Services.DashboardService",
            "ClinicaMaisSaude.Infrastructure.Services.EscalaService",
            "ClinicaMaisSaude.Infrastructure.Services.EspecialidadeService",
            "ClinicaMaisSaude.Infrastructure.Services.ModeloDeclaracaoService",
            "ClinicaMaisSaude.Infrastructure.Services.PerfilService",
            "ClinicaMaisSaude.Infrastructure.Services.PrimeiroAcessoService",
            "ClinicaMaisSaude.Infrastructure.Services.ProfissionalService",
            "ClinicaMaisSaude.Infrastructure.Services.RecuperacaoSenhaService",
            "ClinicaMaisSaude.Infrastructure.Services.VerificacaoEmailService",
            "ClinicaMaisSaude.API.Services.NotificacaoBackgroundService",
            // Atenção: o ArchUnitNET ignora o código gerado para lambdas. Uma lambda no Program.cs que use o
            // DbContext não é vista por esta regra; por isso middlewares ficam em classes (ex.: ContaBloqueadaMiddleware).
            // Os seeders (Infrastructure.Data) rodam no Program.cs e já estão cobertos pela linha de Data.
        };

        private static string[] TiposQueUsamODbContext() =>
            Types().That().DependOnAny(Classes().That().AreAssignableTo(typeof(ClinicaDbContext)))
                .GetObjects(Sistema)
                .Select(t => t.FullName)
                .ToArray();

        [Fact]
        public void Lista_de_divida_nao_tem_item_ja_resolvido()
        {
            // Quando um service da lista deixa de usar o DbContext, ele precisa sair dela;
            // senão a lista volta a permitir o que já foi corrigido.
            var usam = TiposQueUsamODbContext();
            var resolvidos = UsamDbContextPermitidos
                .Where(p => !p.EndsWith('.'))
                .Where(p => !usam.Any(nome => nome == p || nome.StartsWith(p + "+", StringComparison.Ordinal) || nome.StartsWith(p + "<", StringComparison.Ordinal)))
                .ToArray();

            Assert.True(resolvidos.Length == 0,
                "Estes itens não usam mais o ClinicaDbContext. Tire-os de UsamDbContextPermitidos: " + string.Join(", ", resolvidos));
        }

        [Fact]
        public void Nenhum_tipo_novo_passa_a_usar_o_DbContext_direto()
        {
            var usam = TiposQueUsamODbContext();

            var novos = usam.Where(nome => !UsamDbContextPermitidos.Any(p => nome.StartsWith(p, StringComparison.Ordinal))).ToArray();

            Assert.True(novos.Length == 0,
                "Estes tipos passaram a usar o ClinicaDbContext direto. Use um repositório ou o IUnitOfWork: "
                + string.Join(", ", novos));
        }
    }
}
