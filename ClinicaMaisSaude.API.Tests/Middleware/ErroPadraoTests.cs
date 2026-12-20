using System;
using System.Collections.Generic;
using ClinicaMaisSaude.API.Middleware;
using ClinicaMaisSaude.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaMaisSaude.API.Tests.Middleware
{
    // Todo erro da API sai no mesmo formato: title, status, detail, message (o que o front lê) e traceId.
    public class ErroPadraoTests
    {
        private static ProblemDetails Customizar(ProblemDetails problema, int statusDaResposta = 0)
        {
            var http = new DefaultHttpContext();
            if (statusDaResposta != 0) http.Response.StatusCode = statusDaResposta;
            ErroPadrao.Customizar(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problema });
            return problema;
        }

        [Fact]
        public void Erro_com_detalhe_mantem_o_texto_e_copia_para_message()
        {
            var p = Customizar(new ProblemDetails { Status = 400, Title = "Regra de negócio violada", Detail = "Horário indisponível." });

            Assert.Equal("Regra de negócio violada", p.Title);
            Assert.Equal("Horário indisponível.", p.Detail);
            Assert.Equal("Horário indisponível.", p.Extensions["message"]);
            Assert.True(p.Extensions.ContainsKey("traceId"));
        }

        [Fact]
        public void Erro_de_validacao_ganha_titulo_em_portugues_e_junta_as_mensagens()
        {
            var p = Customizar(new HttpValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["Observacao"] = new[] { "A observação deve ter pelo menos 5 caracteres." },
                ["NovaData"] = new[] { "A nova data deve ser no futuro." },
            })
            { Status = 400, Title = "One or more validation errors occurred." });

            Assert.Equal("Requisição inválida", p.Title);
            Assert.Contains("A observação deve ter pelo menos 5 caracteres.", p.Detail);
            Assert.Contains("A nova data deve ser no futuro.", p.Detail);
            Assert.Equal(p.Detail, p.Extensions["message"]);
        }

        [Theory]
        [InlineData(401, "Não autorizado")]
        [InlineData(403, "Acesso negado")]
        [InlineData(404, "Recurso não encontrado")]
        [InlineData(429, "Limite de requisições excedido")]
        public void Erro_sem_texto_do_framework_ganha_mensagem_em_portugues(int status, string titulo)
        {
            // Ex.: o 401 do [Authorize] e o 429 do rate limit chegam só com o status da resposta.
            var p = Customizar(new ProblemDetails { Title = "Unauthorized" }, statusDaResposta: status);

            Assert.Equal(status, p.Status);
            Assert.Equal(titulo, p.Title);
            Assert.False(string.IsNullOrWhiteSpace(p.Detail));
            Assert.Equal(p.Detail, p.Extensions["message"]);
        }

        [Fact]
        public void Excecao_nao_mapeada_vira_500_sem_vazar_a_mensagem_interna()
        {
            var (status, _, detalhe) = GlobalExceptionHandler.Mapear(new InvalidOperationException("connection string xyz"));

            Assert.Equal(500, status);
            Assert.Null(detalhe); // o handler usa o texto genérico do ErroPadrao
        }

        [Theory]
        [InlineData(typeof(NotFoundException), 404)]
        [InlineData(typeof(ValidationException), 400)]
        [InlineData(typeof(BusinessRuleException), 400)]
        [InlineData(typeof(ForbiddenException), 403)]
        [InlineData(typeof(UnauthorizedException), 401)]
        [InlineData(typeof(ConflictException), 409)]
        public void Excecoes_da_aplicacao_tem_status_e_mensagem_proprios(Type tipo, int statusEsperado)
        {
            var excecao = (Exception)Activator.CreateInstance(tipo, "mensagem para o usuário")!;

            var (status, _, detalhe) = GlobalExceptionHandler.Mapear(excecao);

            Assert.Equal(statusEsperado, status);
            Assert.Equal("mensagem para o usuário", detalhe);
        }
    }
}
