using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Xunit;

namespace ClinicaMaisSaude.API.Tests.Arquitetura
{
    /// <summary>
    /// Confere o contrato gerado no build (contrato/openapi.json, docs/adr/0013). O build da API roda
    /// antes dos testes, então o arquivo lido aqui é o do código atual.
    /// </summary>
    public class ContratoOpenApiTests
    {
        private static readonly JsonObject Documento = Ler();
        private static JsonObject Schemas => Documento["components"]!["schemas"]!.AsObject();

        private static string[] Obrigatorios(string schema) =>
            Schemas[schema]!["required"]?.AsArray().Select(n => n!.GetValue<string>()).OrderBy(n => n).ToArray() ?? Array.Empty<string>();

        [Fact]
        public void Toda_resposta_de_sucesso_tem_corpo_descrito_ou_e_204()
        {
            var operacoes = Documento["paths"]!.AsObject()
                .SelectMany(p => p.Value!.AsObject().Select(o => (rota: $"{o.Key.ToUpperInvariant()} {p.Key}", respostas: o.Value!["responses"]!.AsObject())))
                .ToArray();

            var semCorpo = operacoes
                .Where(o => !o.respostas.Any(r => r.Key == "204" || (r.Key.StartsWith('2') && r.Value!["content"] != null)))
                .Select(o => o.rota)
                .ToArray();

            Assert.Equal(81, operacoes.Length);
            Assert.Empty(semCorpo);
        }

        [Fact]
        public void Campos_sempre_enviados_sao_obrigatorios_nas_respostas()
        {
            Assert.Equal(new[] { "mensagem" }, Obrigatorios("MensagemResponse"));
            Assert.Equal(new[] { "id", "nome" }, Obrigatorios("EspecialidadeResponse"));
        }

        [Fact]
        public void Campos_que_podem_nao_vir_continuam_opcionais()
        {
            // crm, ufCrm e especialidades não vêm no perfil do paciente (JsonIgnore WhenWritingNull).
            Assert.Equal(new[] { "cpf", "email", "fotoBase64", "nome", "telefone", "tipo" }, Obrigatorios("PerfilResponse"));
            // A sugestão da IA tem três formatos; nenhum campo vem sempre.
            Assert.Empty(Obrigatorios("SugestaoTriagemResponse"));
        }

        [Fact]
        public void Requisicoes_nao_ganham_campos_obrigatorios()
        {
            // Quem pode omitir campo na requisição é o cliente; a validação continua no back.
            Assert.Empty(Obrigatorios("LoginRequest"));
            Assert.Empty(Obrigatorios("AgendamentoRequest"));
            Assert.Empty(Obrigatorios("RespostaDeclaracaoItem")); // tipo aninhado dentro de uma requisição
        }

        private static JsonObject Ler()
        {
            var pasta = new DirectoryInfo(AppContext.BaseDirectory);
            while (pasta != null && !File.Exists(Path.Combine(pasta.FullName, "ClinicaMaisSaude.slnx")))
                pasta = pasta.Parent;
            var arquivo = Path.Combine(pasta?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada."),
                "contrato", "openapi.json");
            return JsonNode.Parse(File.ReadAllText(arquivo))!.AsObject();
        }
    }
}
