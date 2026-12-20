using System.Diagnostics;
using ClinicaMaisSaude.API.Middleware;
using Microsoft.AspNetCore.Http;

namespace ClinicaMaisSaude.API.Tests.Middleware
{
    public class RastreioMiddlewareTests
    {
        [Fact]
        public void Usa_o_trace_id_da_requisicao_que_tambem_aparece_no_log()
        {
            using var atividade = new Activity("requisicao-de-teste").SetIdFormat(ActivityIdFormat.W3C).Start();

            var id = RastreioMiddleware.IdentificadorDe(new DefaultHttpContext());

            Assert.Equal(atividade.TraceId.ToString(), id);
            Assert.Equal(32, id.Length);
        }

        [Fact]
        public void Sem_trace_ativo_usa_o_identificador_do_ASP_NET()
        {
            Activity.Current = null;
            var contexto = new DefaultHttpContext { TraceIdentifier = "0HN-ABC:00000001" };

            Assert.Equal("0HN-ABC:00000001", RastreioMiddleware.IdentificadorDe(contexto));
        }
    }
}
