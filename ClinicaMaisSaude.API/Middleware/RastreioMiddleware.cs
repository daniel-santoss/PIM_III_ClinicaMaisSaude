using Microsoft.AspNetCore.Http;
using System.Diagnostics;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.API.Middleware
{
    /// <summary>
    /// Devolve em toda resposta o cabeçalho X-Trace-Id: o mesmo identificador que aparece em cada linha de
    /// log daquela requisição (TraceId, padrão W3C) e no "traceId" dos erros. Com ele, um erro relatado
    /// pelo usuário ou visto no navegador é achado no log. Se o cliente mandar o cabeçalho "traceparent",
    /// o ASP.NET Core reaproveita o trace dele, e a requisição fica ligada de ponta a ponta.
    /// </summary>
    public class RastreioMiddleware
    {
        public const string Cabecalho = "X-Trace-Id";

        private readonly RequestDelegate _next;

        public RastreioMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[Cabecalho] = IdentificadorDe(context);
                return Task.CompletedTask;
            });
            return _next(context);
        }

        public static string IdentificadorDe(HttpContext context) =>
            Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    }
}
