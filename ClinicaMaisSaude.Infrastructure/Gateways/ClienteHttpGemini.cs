using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace ClinicaMaisSaude.Infrastructure.Gateways
{
    /// <summary>
    /// Cliente HTTP da API do Gemini, com resiliência (docs/adr/0008):
    /// - nova tentativa (até 2) só para falha passageira: 5xx, 408, timeout e erro de rede;
    /// - o 429 (cota do plano gratuito) NÃO é repetido: insistir só gasta a cota e atrasa a resposta;
    /// - disjuntor: com metade das chamadas falhando, para de chamar o Gemini por 30 s e responde na hora;
    /// - 10 s por tentativa e 25 s no total, para o paciente não ficar esperando indefinidamente.
    /// </summary>
    public static class ClienteHttpGemini
    {
        public const string Nome = "gemini";

        public static IHttpClientBuilder AdicionarClienteGemini(this IServiceCollection services, TimeSpan? esperaEntreTentativas = null)
        {
            var builder = services.AddHttpClient(Nome);
            builder.AddStandardResilienceHandler(opcoes =>
            {
                opcoes.Retry.MaxRetryAttempts = 2;
                opcoes.Retry.BackoffType = DelayBackoffType.Exponential;
                opcoes.Retry.UseJitter = true;
                opcoes.Retry.Delay = esperaEntreTentativas ?? TimeSpan.FromSeconds(1);
                opcoes.Retry.ShouldHandle = args => ValueTask.FromResult(EhFalhaPassageira(args.Outcome));

                opcoes.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
                opcoes.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(25);

                opcoes.CircuitBreaker.FailureRatio = 0.5;
                opcoes.CircuitBreaker.MinimumThroughput = 5;
                opcoes.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
                opcoes.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
            });
            return builder;
        }

        public static bool EhFalhaPassageira(Outcome<HttpResponseMessage> resultado)
        {
            if (resultado.Exception is HttpRequestException or Polly.Timeout.TimeoutRejectedException)
                return true;
            if (resultado.Result is not { } resposta)
                return false;
            return resposta.StatusCode == HttpStatusCode.RequestTimeout || (int)resposta.StatusCode >= 500;
        }
    }
}
