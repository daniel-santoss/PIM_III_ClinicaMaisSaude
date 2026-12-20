using ClinicaMaisSaude.API.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace ClinicaMaisSaude.API.Tests.Arquitetura
{
    /// <summary>
    /// Toda ação declara o formato da resposta (docs/adr/0013): é dele que sai o openapi.json e, do
    /// openapi.json, os tipos TypeScript do web e do mobile. Uma ação sem tipo vira "qualquer coisa"
    /// no front, e o compilador do front deixa de avisar quando o back muda.
    /// </summary>
    public class ContratoDasRespostasTests
    {
        private static MethodInfo[] Acoes() =>
            typeof(AuthController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
                .ToArray();

        private static Type SemTask(Type tipo) =>
            tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(Task<>) ? tipo.GetGenericArguments()[0] : tipo;

        private static Type? TipoDeclarado(MethodInfo acao)
        {
            var retorno = SemTask(acao.ReturnType);
            return retorno.IsGenericType && retorno.GetGenericTypeDefinition() == typeof(ActionResult<>)
                ? retorno.GetGenericArguments()[0]
                : null;
        }

        [Fact]
        public void Toda_acao_declara_o_tipo_da_resposta()
        {
            // ActionResult<T> ou, para 204 e arquivos, [ProducesResponseType] com o status.
            var semTipo = Acoes()
                .Where(a => TipoDeclarado(a) == null && !a.GetCustomAttributes().OfType<ProducesResponseTypeAttribute>().Any())
                .Select(a => $"{a.DeclaringType!.Name}.{a.Name}")
                .ToArray();

            Assert.True(semTipo.Length == 0,
                "Ações sem tipo de resposta (use ActionResult<T> ou [ProducesResponseType]): " + string.Join(", ", semTipo));
        }

        [Fact]
        public void Nenhuma_acao_declara_object()
        {
            var genericas = Acoes()
                .Where(a => TipoDeclarado(a) is { } t && (t == typeof(object) || t.GetGenericArguments().Contains(typeof(object))))
                .Select(a => $"{a.DeclaringType!.Name}.{a.Name}")
                .ToArray();

            Assert.Empty(genericas);
        }

        // Ok(new { ... }) compila numa ação ActionResult<MensagemResponse>, e o JSON real deixa de bater
        // com o declarado. Por isso a checagem é no código-fonte dos controllers.
        [Fact]
        public void Controllers_nao_respondem_com_objeto_anonimo()
        {
            var pasta = Path.Combine(RaizDoRepositorio(), "ClinicaMaisSaude.API", "Controllers");
            var anonimo = new Regex(@"\b(Ok|Created|CreatedAtAction|Accepted)\(\s*(""[^""]*""\s*,\s*)?new\s*\{");

            var ofensores = Directory.GetFiles(pasta, "*.cs")
                .Where(f => anonimo.IsMatch(File.ReadAllText(f)))
                .Select(Path.GetFileName)
                .ToArray();

            Assert.True(ofensores.Length == 0, "Resposta com objeto anônimo em: " + string.Join(", ", ofensores));
        }

        private static string RaizDoRepositorio()
        {
            var pasta = new DirectoryInfo(AppContext.BaseDirectory);
            while (pasta != null && !File.Exists(Path.Combine(pasta.FullName, "ClinicaMaisSaude.slnx")) && !Directory.Exists(Path.Combine(pasta.FullName, ".git")))
                pasta = pasta.Parent;
            return pasta?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
        }
    }
}
