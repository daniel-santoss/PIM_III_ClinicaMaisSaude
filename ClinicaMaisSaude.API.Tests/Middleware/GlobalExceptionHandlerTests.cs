using System;
using System.Threading;
using System.Threading.Tasks;
using ClinicaMaisSaude.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaMaisSaude.API.Tests.Middleware
{
    public class GlobalExceptionHandlerTests
    {
        private sealed class ProblemasFalso : IProblemDetailsService
        {
            public int Escritas { get; private set; }
            public ValueTask WriteAsync(ProblemDetailsContext context) { Escritas++; return ValueTask.CompletedTask; }
        }

        private static (GlobalExceptionHandler Handler, ProblemasFalso Problemas) Montar()
        {
            var problemas = new ProblemasFalso();
            return (new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance, problemas), problemas);
        }

        [Fact]
        public async Task Cliente_que_desistiu_nao_vira_erro_500()
        {
            var (handler, problemas) = Montar();
            using var abortada = new CancellationTokenSource();
            abortada.Cancel();
            var http = new DefaultHttpContext { RequestAborted = abortada.Token };

            var tratou = await handler.TryHandleAsync(http, new OperationCanceledException(), CancellationToken.None);

            Assert.True(tratou);
            Assert.Equal(GlobalExceptionHandler.StatusClienteDesistiu, http.Response.StatusCode);
            Assert.Equal(0, problemas.Escritas); // não há para quem responder
        }

        [Fact]
        public async Task Cancelamento_sem_o_cliente_ter_desistido_continua_sendo_erro()
        {
            // Ex.: um timeout interno. Isso é falha do sistema e precisa aparecer como 500.
            var (handler, problemas) = Montar();
            var http = new DefaultHttpContext();

            await handler.TryHandleAsync(http, new OperationCanceledException(), CancellationToken.None);

            Assert.Equal(500, http.Response.StatusCode);
            Assert.Equal(1, problemas.Escritas);
        }
    }
}
