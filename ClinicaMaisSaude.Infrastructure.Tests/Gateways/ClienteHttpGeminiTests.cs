using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ClinicaMaisSaude.Infrastructure.Gateways;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Gateways
{
    // A política do cliente do Gemini: repete falha passageira, não repete cota estourada (429).
    public class ClienteHttpGeminiTests
    {
        private sealed class GeminiFalso : HttpMessageHandler
        {
            private readonly Queue<HttpStatusCode> _respostas;
            public int Chamadas { get; private set; }

            public GeminiFalso(params HttpStatusCode[] respostas) => _respostas = new Queue<HttpStatusCode>(respostas);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Chamadas++;
                var status = _respostas.Count > 0 ? _respostas.Dequeue() : HttpStatusCode.OK;
                return Task.FromResult(new HttpResponseMessage(status));
            }
        }

        private static (HttpClient Cliente, GeminiFalso Gemini) Montar(params HttpStatusCode[] respostas)
        {
            var gemini = new GeminiFalso(respostas);
            var services = new ServiceCollection();
            services.AdicionarClienteGemini(esperaEntreTentativas: TimeSpan.FromMilliseconds(10))
                .ConfigurePrimaryHttpMessageHandler(() => gemini);
            var cliente = services.BuildServiceProvider()
                .GetRequiredService<IHttpClientFactory>()
                .CreateClient(ClienteHttpGemini.Nome);
            return (cliente, gemini);
        }

        [Fact]
        public async Task Falha_passageira_e_repetida_ate_dar_certo()
        {
            var (cliente, gemini) = Montar(HttpStatusCode.ServiceUnavailable, HttpStatusCode.InternalServerError, HttpStatusCode.OK);

            var resposta = await cliente.GetAsync("https://gemini.teste/v1");

            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            Assert.Equal(3, gemini.Chamadas);
        }

        [Fact]
        public async Task Desiste_depois_de_duas_novas_tentativas()
        {
            var (cliente, gemini) = Montar(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable,
                HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

            var resposta = await cliente.GetAsync("https://gemini.teste/v1");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
            Assert.Equal(3, gemini.Chamadas); // 1 chamada + 2 novas tentativas
        }

        [Fact]
        public async Task Cota_estourada_nao_e_repetida()
        {
            var (cliente, gemini) = Montar(HttpStatusCode.TooManyRequests, HttpStatusCode.OK);

            var resposta = await cliente.GetAsync("https://gemini.teste/v1");

            Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
            Assert.Equal(1, gemini.Chamadas);
        }

        [Fact]
        public async Task Erro_do_pedido_nao_e_repetido()
        {
            var (cliente, gemini) = Montar(HttpStatusCode.BadRequest, HttpStatusCode.OK);

            var resposta = await cliente.GetAsync("https://gemini.teste/v1");

            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
            Assert.Equal(1, gemini.Chamadas);
        }
    }
}
