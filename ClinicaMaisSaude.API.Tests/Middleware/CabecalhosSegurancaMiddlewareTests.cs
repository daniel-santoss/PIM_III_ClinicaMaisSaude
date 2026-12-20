using ClinicaMaisSaude.API.Middleware;
using Microsoft.AspNetCore.Http;

namespace ClinicaMaisSaude.API.Tests.Middleware
{
    public class CabecalhosSegurancaMiddlewareTests
    {
        [Fact]
        public void Rota_da_api_recebe_todos_os_cabecalhos()
        {
            var cabecalhos = new HeaderDictionary();

            CabecalhosSegurancaMiddleware.Aplicar("/api/Agendamentos", cabecalhos);

            Assert.Equal("nosniff", cabecalhos["X-Content-Type-Options"]);
            Assert.Equal("DENY", cabecalhos["X-Frame-Options"]);
            Assert.Equal("no-referrer", cabecalhos["Referrer-Policy"]);
            Assert.Contains("default-src 'none'", cabecalhos["Content-Security-Policy"].ToString());
            Assert.Contains("frame-ancestors 'none'", cabecalhos["Content-Security-Policy"].ToString());
        }

        [Fact]
        public void Swagger_nao_recebe_a_csp_fechada()
        {
            // O Swagger UI (só em Development) precisa carregar scripts e estilos.
            var cabecalhos = new HeaderDictionary();

            CabecalhosSegurancaMiddleware.Aplicar("/swagger/index.html", cabecalhos);

            Assert.False(cabecalhos.ContainsKey("Content-Security-Policy"));
            Assert.Equal("nosniff", cabecalhos["X-Content-Type-Options"]);
        }
    }
}
